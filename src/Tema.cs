using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace MCLauncher
{
    /// <summary>Claro ou escuro, conforme o Windows.</summary>
    public static class Tema
    {
        static bool escuro;

        public static void Aplicar(Application app)
        {
            escuro = Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1), 0);
#if DEBUG
            var t = Environment.GetEnvironmentVariable("MCLAUNCHER_TEMA");
            if (!string.IsNullOrEmpty(t)) escuro = t == "escuro";
#endif
            foreach (var d in new[] { escuro ? "Escuro" : "Claro", "Estilos" })
                app.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(new Uri("/MC-Launcher;component/ui/" + d + ".xaml", UriKind.Relative)));
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamanho);

        public static void Barra(Window janela)
        {
            janela.SourceInitialized += (s, e) =>
            {
                try
                {
                    var h = new WindowInteropHelper(janela).Handle;
                    int v = escuro ? 1 : 0;
                    DwmSetWindowAttribute(h, 20, ref v, 4);
                    int cor = escuro ? 0x001D100A : 0x00FBF6F4; // Fundo, em BGR
                    DwmSetWindowAttribute(h, 35, ref cor, 4);
                }
                catch { }
            };
        }
    }
}
