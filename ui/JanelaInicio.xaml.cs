using System;
using System.Windows;
using System.Windows.Controls;

namespace MCAbridor
{
    public partial class JanelaInicio : Window
    {
        public JanelaInicio(string textoAviso)
        {
            InitializeComponent();
            Tema.Barra(this);
            var v = Instalacao.Versao;
            versao.Text = "MC Abridor " + v.Major + "." + v.Minor + "." + v.Build;
            if (textoAviso != null) Avisar(textoAviso);
            Montar();
            Activated += (s, e) => Montar();
        }

        void Avisar(string t)
        {
            aviso.Text = t;
            caixaAviso.Visibility = Visibility.Visible;
        }

        void Montar()
        {
            lista.Children.Clear();
            foreach (var p in Catalogo.Programas) if (p.DeBaixar) lista.Children.Add(Linha(p));
        }

        UIElement Linha(Programa p)
        {
            var a = new Atualizador(p);
            var nome = new TextBlock { Text = p.Nome, FontSize = 16, FontWeight = FontWeights.Bold };
            var sub = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), Text = p.Descricao + (a.Instalado ? (a.LerEstado().Versao is string v ? " · " + v : "") : " · será baixado ao abrir") };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "Texto3");

            var acoes = new WrapPanel { Margin = new Thickness(-10, 6, 0, -4) };
            acoes.Children.Add(Texto("Atalho na área de trabalho", () => { Instalacao.AtalhoNaMesa(p); Avisar("Atalho do " + p.Nome + " criado na área de trabalho."); }));
            if (a.TemAnterior)
                acoes.Children.Add(Texto("Voltar para " + a.LerEstado().Anterior, () =>
                {
                    if (MessageBox.Show(this, "Voltar o " + p.Nome + " para a versão anterior? Ele fica nela até sair uma versão mais nova.", "MC Abridor", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    a.VoltarVersao();
                    Avisar(p.Nome + " voltou para a versão anterior.");
                    Montar();
                }));

            var textos = new StackPanel();
            textos.Children.Add(nome);
            textos.Children.Add(sub);
            textos.Children.Add(acoes);
            var abrir = new Button { Content = "Abrir", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            abrir.Click += async (s, e) =>
            {
                abrir.IsEnabled = false;
                await new JanelaAbrir(p).Executar();
                Montar();
            };
            var linha = new DockPanel();
            DockPanel.SetDock(abrir, Dock.Right);
            linha.Children.Add(abrir);
            linha.Children.Add(textos);
            var cartao = new Border { Child = linha, Margin = new Thickness(0, 0, 0, 8) };
            cartao.SetResourceReference(StyleProperty, "CartaoEstilo");
            return cartao;
        }

        Button Texto(string t, Action fazer)
        {
            var b = new Button { Content = t };
            b.SetResourceReference(StyleProperty, "BotaoTexto");
            b.Click += (s, e) => { try { fazer(); } catch (Exception x) { Avisar(x.Message); } };
            return b;
        }

        void Remover_Click(object s, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Remover o abridor e os programas que ele baixou neste PC? Os trabalhos e configurações de cada programa ficam.", "MC Abridor", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try { Instalacao.Remover(); Application.Current.Shutdown(); }
            catch (Exception x) { Avisar(x.Message); }
        }
    }
}
