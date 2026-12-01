using System;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace MCAbridor
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
#if DEBUG
            if (args.Length == 2 && args[0] == "--preparar") return Testar(args[1]);
            if (args.Length == 2 && args[0] == "--voltar") { new Atualizador(Catalogo.PorId(args[1])).VoltarVersao(); return 0; }
#endif
            var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
            Tema.Aplicar(app);
            Instalacao.Limpar();

            var id = IdPedido(args);
            var prog = id == null ? null : Catalogo.PorId(id);
            if (prog != null && !prog.DeBaixar)
            {
                try { Sites.Abrir(prog); }
                catch (Exception e) { Instalacao.Registrar(id, e); MessageBox.Show("Não deu para abrir o " + prog.Nome + ".", "MC Abridor"); }
                Instalacao.AtualizarSe().GetAwaiter().GetResult();
                return 0;
            }
            if (prog != null)
            {
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                app.Startup += async (s, e) =>
                {
                    await new JanelaAbrir(prog).Executar();
                    await Task.Run(() => Instalacao.AtualizarSe());
                    app.Shutdown();
                };
                return app.Run();
            }

            string aviso = null;
            if (args.Length > 0 && id != null) aviso = "Este programa não está na lista. Feche e abra de novo daqui a pouco: o abridor pode estar se atualizando.";
            try { Instalacao.Instalar(); }
            catch (Exception e) { Instalacao.Registrar("instalar", e); aviso = "Não deu para instalar: " + e.Message; }
            // Pedido desconhecido pode ser de um abridor mais novo: confere na hora
            Task.Run(() => Instalacao.AtualizarSe(aviso != null));
            return app.Run(new JanelaInicio(aviso));
        }

        /// <summary>"mchub://abrir/fotoprint" ou "abrir fotoprint". Qualquer outra coisa é ignorada.</summary>
        public static string IdPedido(string[] args)
        {
            if (args.Length == 2 && args[0] == "abrir" && Regex.IsMatch(args[1], @"\A[a-z0-9-]{1,30}\z")) return args[1];
            if (args.Length != 1) return null;
            var m = Regex.Match(args[0], @"\Amchub://abrir/([a-z0-9-]{1,30})/?\z");
            return m.Success ? m.Groups[1].Value : null;
        }

#if DEBUG
        static int Testar(string id)
        {
            try
            {
                var a = new Atualizador(Catalogo.PorId(id));
                var aviso = a.Preparar((t, x) => { }, CancellationToken.None).GetAwaiter().GetResult();
                var e = a.LerEstado();
                System.IO.File.WriteAllText(System.IO.Path.Combine(Instalacao.Pasta, "saida.txt"), "ok|" + e.Versao + "|" + e.Anterior + "|" + e.Pular + "|" + aviso + "|" + System.IO.File.ReadAllText(a.Exe));
                return 0;
            }
            catch (Exception e)
            {
                System.IO.Directory.CreateDirectory(Instalacao.Pasta);
                System.IO.File.WriteAllText(System.IO.Path.Combine(Instalacao.Pasta, "saida.txt"), "erro|" + e.GetType().Name + "|" + e.Message);
                return 1;
            }
        }
#endif
    }
}
