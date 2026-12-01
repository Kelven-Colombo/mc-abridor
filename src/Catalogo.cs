using System.Collections.Generic;
using System.Linq;

namespace MCAbridor
{
    public class Programa
    {
        public string Id, Nome, Descricao, Repo, Arquivo;
    }

    /// <summary>
    /// Os programas que o abridor conhece. Fica dentro do .exe de propósito: um site não consegue
    /// pedir para abrir ou baixar nada fora desta lista. Programa novo = versão nova do abridor (ele se atualiza).
    /// </summary>
    public static class Catalogo
    {
        public const string RepoAbridor = "Kelven-Colombo/mc-abridor";
        public const string ArquivoAbridor = "MC-Abridor.exe";

        public static readonly IReadOnlyList<Programa> Programas = new[]
        {
            new Programa { Id = "fotoprint", Nome = "FotoPrint", Descricao = "Impressão de fotos em layouts", Repo = "Kelven-Colombo/FotoPrint", Arquivo = "FotoPrint.exe" },
            new Programa { Id = "kbench", Nome = "K-Bench", Descricao = "Manutenção e diagnóstico do PC", Repo = "Kelven-Colombo/K-Bench", Arquivo = "K-Bench.exe" },
        };

        public static Programa PorId(string id) => Programas.FirstOrDefault(p => p.Id == id);
    }
}
