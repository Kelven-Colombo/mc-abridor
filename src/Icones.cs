using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MCLauncher
{
    /// <summary>O ícone de cada programa, tirado do próprio .exe instalado.</summary>
    public static class Icones
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint PrivateExtractIcons(string arquivo, int indice, int cx, int cy, IntPtr[] icones, uint[] ids, uint quantos, uint opcoes);

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icone);

        static readonly Dictionary<string, ImageSource> guardados = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        /// <summary>null se o programa ainda não está no PC ou o .exe não tem ícone.</summary>
        public static ImageSource De(string exe)
        {
            try
            {
                if (!File.Exists(exe)) return null;
                // A chave muda quando o .exe é trocado por outra versão
                var chave = exe + "|" + File.GetLastWriteTimeUtc(exe).Ticks;
                if (guardados.TryGetValue(chave, out var img)) return img;
                var h = new IntPtr[1];
                // 96 px: fica nítido até 200% de escala
                if (PrivateExtractIcons(exe, 0, 96, 96, h, new uint[1], 1, 0) == 0 || h[0] == IntPtr.Zero) return guardados[chave] = null;
                try
                {
                    var b = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    b.Freeze();
                    return guardados[chave] = b;
                }
                finally { DestroyIcon(h[0]); }
            }
            catch { return null; }
        }
    }
}
