using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MCLauncher
{
    public class Pacote
    {
        public string Url, Sha256;
        public long Tamanho;
    }

    /// <summary>Consulta e baixa as releases do GitHub.</summary>
    public static class GitHub
    {
        static string site = "https://github.com", api = "https://api.github.com";
        static readonly HttpClient semDesvio = Cliente(false), comDesvio = Cliente(true);

        static GitHub()
        {
#if DEBUG
            // Só para os testes com servidor falso; a versão publicada fala apenas com o GitHub
            var falso = Environment.GetEnvironmentVariable("MCLAUNCHER_SERVIDOR");
            if (!string.IsNullOrEmpty(falso)) { site = falso; api = falso + "/api"; }
#endif
        }

        static HttpClient Cliente(bool desvio)
        {
            var c = new HttpClient(new HttpClientHandler { AllowAutoRedirect = desvio }) { Timeout = Timeout.InfiniteTimeSpan };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("MC-Launcher");
            return c;
        }

        /// <summary>Repositórios renomeados no GitHub: nome antigo → nome novo, achados ao procurar versão.</summary>
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> renomeados = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
        static readonly Regex Ultima = new Regex(@"\A/([A-Za-z0-9-]+/[A-Za-z0-9._-]+)/releases/latest\z", RegexOptions.CultureInvariant);

        static string Nome(string repo) => renomeados.TryGetValue(repo, out var novo) ? novo : repo;

        /// <summary>
        /// Versão (tag) da última release; null se não há nenhuma. Usa o desvio da página em vez da API:
        /// a API limita a 60 consultas por hora e a loja toda sai pela mesma internet.
        /// Se o repositório foi renomeado, o GitHub desvia para o nome novo: segue, mas só dentro do próprio GitHub.
        /// </summary>
        public static async Task<string> UltimaVersao(string repo, CancellationToken ct)
        {
            for (var tentativa = 0; tentativa < 3; tentativa++)
            {
                using (var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    prazo.CancelAfter(6000);
                    using (var r = await semDesvio.GetAsync(site + "/" + Nome(repo) + "/releases/latest", HttpCompletionOption.ResponseHeadersRead, prazo.Token).ConfigureAwait(false))
                    {
                        var destino = r.Headers.Location?.OriginalString ?? "";
                        const string marca = "/releases/tag/";
                        var i = destino.IndexOf(marca, StringComparison.Ordinal);
                        if (i >= 0) return Uri.UnescapeDataString(destino.Substring(i + marca.Length));
                        if (destino.StartsWith(site + "/", StringComparison.OrdinalIgnoreCase)) destino = destino.Substring(site.Length);
                        var m = Ultima.Match(destino);
                        if (m.Success && !string.Equals(m.Groups[1].Value, Nome(repo), StringComparison.OrdinalIgnoreCase))
                        {
                            renomeados[repo] = m.Groups[1].Value;
                            continue;
                        }
                        if ((int)r.StatusCode >= 400) throw new HttpRequestException("GitHub respondeu " + (int)r.StatusCode);
                        return null;
                    }
                }
            }
            throw new HttpRequestException("O GitHub desviou demais.");
        }

        static readonly Regex Digest = new Regex(@"sha256:([0-9a-f]{64})", RegexOptions.CultureInvariant);

        /// <summary>
        /// Endereço e SHA-256 do arquivo da release. Lê primeiro a página da release, que não tem o limite de
        /// 60 consultas por hora da API (a loja toda sai pela mesma internet e o limite acaba). Se a página
        /// não trouxer o arquivo com o SHA-256, usa a API.
        /// </summary>
        public static async Task<Pacote> Pacote(string repo, string versao, string arquivo, CancellationToken ct)
        {
            repo = Nome(repo);
            try
            {
                var p = await PacoteDaPagina(repo, versao, arquivo, ct).ConfigureAwait(false);
                if (p != null) return p;
            }
            catch (Exception) when (!ct.IsCancellationRequested) { }
            return await PacoteDaApi(repo, versao, arquivo, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// A lista de arquivos da release (a mesma que aparece na página). Cada arquivo fica num item
        /// &lt;li&gt; com o link e o "sha256:...". O tamanho exato vem depois, no próprio download.
        /// </summary>
        static async Task<Pacote> PacoteDaPagina(string repo, string versao, string arquivo, CancellationToken ct)
        {
            using (var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                prazo.CancelAfter(10000);
                var tag = Uri.EscapeDataString(versao);
                using (var r = await comDesvio.GetAsync(site + "/" + repo + "/releases/expanded_assets/" + tag, prazo.Token).ConfigureAwait(false))
                {
                    if (!r.IsSuccessStatusCode) return null;
                    var html = await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var caminho = "/" + repo + "/releases/download/" + tag + "/" + Uri.EscapeDataString(arquivo);
                    string sha = null;
                    foreach (var item in html.Split(new[] { "<li" }, StringSplitOptions.None))
                    {
                        if (item.IndexOf("href=\"" + caminho + "\"", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        var achados = Digest.Matches(item).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                        // Dois itens com o mesmo link ou dois SHA no item: não dá para ter certeza, usa a API
                        if (sha != null || achados.Count != 1) return null;
                        sha = achados[0];
                    }
                    return sha == null ? null : new Pacote { Url = site + caminho, Sha256 = sha, Tamanho = 0 };
                }
            }
        }

        static async Task<Pacote> PacoteDaApi(string repo, string versao, string arquivo, CancellationToken ct)
        {
            using (var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                prazo.CancelAfter(10000);
                using (var r = await comDesvio.GetAsync(api + "/repos/" + repo + "/releases/tags/" + Uri.EscapeDataString(versao), prazo.Token).ConfigureAwait(false))
                {
                    r.EnsureSuccessStatusCode();
                    var texto = await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var raiz = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(texto);
                    foreach (var o in (object[])raiz["assets"])
                    {
                        var a = (Dictionary<string, object>)o;
                        if ((string)a["name"] != arquivo) continue;
                        var url = (string)a["browser_download_url"];
                        var sha = a.TryGetValue("digest", out var d) ? d as string : null;
                        if (!url.StartsWith(site + "/" + repo + "/releases/download/", StringComparison.Ordinal)) throw new InvalidDataException("Endereço inesperado.");
                        if (sha == null || !sha.StartsWith("sha256:")) throw new InvalidDataException("A versão nova veio sem a conferência de segurança.");
                        return new Pacote { Url = url, Sha256 = sha.Substring(7).ToLowerInvariant(), Tamanho = Convert.ToInt64(a["size"]) };
                    }
                    throw new FileNotFoundException("A versão " + versao + " não tem o arquivo " + arquivo + ".");
                }
            }
        }

        /// <summary>Baixa para o arquivo e confere tamanho e SHA-256. Se algo não bate, apaga e avisa.</summary>
        public static async Task Baixar(Pacote p, string destino, Action<double> progresso, CancellationToken ct)
        {
            try
            {
                using (var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct))
                using (var sha = SHA256.Create())
                {
                    prazo.CancelAfter(30000);
                    using (var r = await comDesvio.GetAsync(p.Url, HttpCompletionOption.ResponseHeadersRead, prazo.Token).ConfigureAwait(false))
                    {
                        r.EnsureSuccessStatusCode();
                        // Pela página da release o tamanho não vem exato: usa o que o download informa
                        var tamanho = p.Tamanho > 0 ? p.Tamanho : r.Content.Headers.ContentLength ?? 0;
                        if (tamanho <= 0) throw new InvalidDataException("O download não informou o tamanho.");
                        using (var origem = await r.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        // Conexão parada por 30 s: fecha e desiste
                        using (prazo.Token.Register(() => origem.Dispose()))
                        using (var saida = new FileStream(destino, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            var bloco = new byte[128 * 1024];
                            long total = 0;
                            int n;
                            while ((n = await origem.ReadAsync(bloco, 0, bloco.Length, prazo.Token).ConfigureAwait(false)) > 0)
                            {
                                prazo.CancelAfter(30000);
                                total += n;
                                if (total > tamanho) throw new InvalidDataException("O arquivo baixado não confere.");
                                sha.TransformBlock(bloco, 0, n, null, 0);
                                saida.Write(bloco, 0, n);
                                progresso?.Invoke((double)total / tamanho);
                            }
                            sha.TransformFinalBlock(bloco, 0, 0);
                            var lido = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
                            if (total != tamanho || lido != p.Sha256) throw new InvalidDataException("O arquivo baixado não confere.");
                        }
                    }
                }
            }
            catch
            {
                try { File.Delete(destino); } catch { }
                throw;
            }
        }
    }
}
