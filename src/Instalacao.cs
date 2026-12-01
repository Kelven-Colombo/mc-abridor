using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace MCAbridor
{
    /// <summary>Instala o abridor no perfil do usuário (sem administrador), registra o mchub:// e se atualiza.</summary>
    public static class Instalacao
    {
        const string Chave = @"Software\Classes\mchub";

        public static readonly string Pasta = PastaBase();
        public static string Exe => Path.Combine(Pasta, Catalogo.ArquivoAbridor);
        static string Atual => Assembly.GetExecutingAssembly().Location;
        public static Version Versao => Assembly.GetExecutingAssembly().GetName().Version;
        static string Atalho => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MC Abridor.lnk");

        static string PastaBase()
        {
#if DEBUG
            var teste = Environment.GetEnvironmentVariable("MCABRIDOR_PASTA");
            if (!string.IsNullOrEmpty(teste)) return teste;
#endif
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MC-Abridor");
        }

        public static bool Rodando => string.Equals(Atual, Exe, StringComparison.OrdinalIgnoreCase);

        /// <summary>Copia o .exe para a pasta dele e registra. Pode repetir à vontade.</summary>
        public static void Instalar()
        {
            Directory.CreateDirectory(Pasta);
            if (!Rodando) Substituir(() => File.Copy(Atual, Exe, true));
            using (var k = Registry.CurrentUser.CreateSubKey(Chave))
            {
                k.SetValue("", "URL:MC Hub");
                k.SetValue("URL Protocol", "");
                using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + Exe + "\",0");
                using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + Exe + "\" \"%1\"");
            }
            CriarAtalho(Atalho, "", "MC Abridor", Exe);
        }

        public static void AtalhoNaMesa(Programa p) =>
            CriarAtalho(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), p.Nome + ".lnk"), "abrir " + p.Id, p.Descricao, new Atualizador(p).Exe);

        /// <summary>Pasta do menu Iniciar com os sites abertos pelo abridor</summary>
        public const string PastaSites = "MC Hub";

        public static void CriarAtalho(string arquivo, string args, string descricao, string icone)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic a = shell.CreateShortcut(arquivo);
            a.TargetPath = Exe;
            a.Arguments = args;
            a.Description = descricao;
            a.WorkingDirectory = Pasta;
            a.IconLocation = icone + ",0";
            a.Save();
        }

        /// <summary>Um .exe aberto não pode ser apagado, mas pode ser renomeado.</summary>
        static void Substituir(Action por)
        {
            var velho = Exe + ".velho";
            if (File.Exists(Exe))
            {
                try { File.Delete(velho); } catch { velho = Exe + "." + Guid.NewGuid().ToString("N") + ".velho"; }
                File.Move(Exe, velho);
            }
            try { por(); }
            catch { if (!File.Exists(Exe) && File.Exists(velho)) File.Move(velho, Exe); throw; }
        }

        public static void Limpar()
        {
            try { foreach (var f in Directory.GetFiles(Pasta, "*.velho")) try { File.Delete(f); } catch { } } catch { }
        }

        /// <summary>O próprio abridor procura versão nova, no máximo a cada 6 horas. Vale na próxima abertura.</summary>
        public static async Task AtualizarSe(bool jaJa = false)
        {
            if (!Rodando) return;
            try
            {
                var marca = Path.Combine(Pasta, "conferido.txt");
                if (!jaJa && File.Exists(marca) && DateTime.UtcNow - File.GetLastWriteTimeUtc(marca) < TimeSpan.FromHours(6)) return;
                using (var prazo = new CancellationTokenSource(TimeSpan.FromMinutes(2)))
                {
                    var tag = await GitHub.UltimaVersao(Catalogo.RepoAbridor, prazo.Token).ConfigureAwait(false);
                    File.WriteAllText(marca, "");
                    if (tag == null || !Version.TryParse(tag.TrimStart('v'), out var nova)) return;
                    var eu = Versao;
                    if (nova <= new Version(eu.Major, eu.Minor, eu.Build)) return;
                    var pacote = await GitHub.Pacote(Catalogo.RepoAbridor, tag, Catalogo.ArquivoAbridor, prazo.Token).ConfigureAwait(false);
                    var novo = Exe + ".novo";
                    await GitHub.Baixar(pacote, novo, null, prazo.Token).ConfigureAwait(false);
                    Substituir(() => File.Move(novo, Exe));
                }
            }
            catch (Exception e) { Registrar("abridor", e); }
        }

        /// <summary>Tira o mchub://, o atalho e os programas baixados. Os dados de cada programa ficam.</summary>
        public static void Remover()
        {
            Registry.CurrentUser.DeleteSubKeyTree(Chave, false);
            try { File.Delete(Atalho); } catch { }
            var mesa = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            try { Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), PastaSites), true); } catch { }
            foreach (var p in Catalogo.Programas)
            {
                var f = Path.Combine(mesa, p.Nome + ".lnk");
                try
                {
                    if (!File.Exists(f)) continue;
                    dynamic a = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(f);
                    if (string.Equals((string)a.TargetPath, Exe, StringComparison.OrdinalIgnoreCase)) File.Delete(f);
                }
                catch { }
            }
            try { Directory.Delete(Path.Combine(Pasta, "programas"), true); } catch { }
            // O .exe em uso se apaga depois de fechar
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + Pasta + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }

        public static void Registrar(string onde, Exception e)
        {
            try
            {
                var f = Path.Combine(Pasta, "erros.log");
                if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + onde + "] " + e.GetType().Name + ": " + e.Message + Environment.NewLine);
            }
            catch { }
        }
    }
}
