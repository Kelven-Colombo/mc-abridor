using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace MCAbridor
{
    /// <summary>Só aparece se precisar baixar, se demorar ou se der erro.</summary>
    public partial class JanelaAbrir : Window
    {
        readonly Programa prog;
        readonly Atualizador atualizador;
        readonly CancellationTokenSource cancelar = new CancellationTokenSource();
        readonly TaskCompletionSource<bool> fechada = new TaskCompletionSource<bool>();

        public JanelaAbrir(Programa p)
        {
            prog = p;
            atualizador = new Atualizador(p);
            InitializeComponent();
            Tema.Barra(this);
            titulo.Text = "Abrindo o " + p.Nome + "…";
            detalhe.Text = "Procurando versão nova.";
            botao.Content = atualizador.Instalado ? "Abrir sem atualizar" : "Cancelar";
            Closed += (s, e) => { cancelar.Cancel(); fechada.TrySetResult(true); };
        }

        public async Task Executar()
        {
            var tarefa = atualizador.Preparar((t, x) => Dispatcher.BeginInvoke(new Action(() => Mostrar(t, x))), cancelar.Token);
            if (await Task.WhenAny(tarefa, Task.Delay(900)) != tarefa && !fechada.Task.IsCompleted) Show();
            try
            {
                var aviso = await tarefa;
                if (fechada.Task.IsCompleted) return; // fechou no X: desistiu
                atualizador.Abrir();
                if (aviso != null)
                {
                    if (!fechada.Task.IsCompleted) { Show(); titulo.Text = "Abrindo o " + prog.Nome + "…"; detalhe.Text = aviso; barra.Visibility = botao.Visibility = Visibility.Collapsed; }
                    await Task.WhenAny(fechada.Task, Task.Delay(3500));
                }
            }
            catch (OperationCanceledException) when (cancelar.IsCancellationRequested) { }
            catch (OperationCanceledException e) when (e.Message == "ocupado") { }
            catch (Exception e)
            {
                Instalacao.Registrar(prog.Id, e);
                if (cancelar.IsCancellationRequested) return;
                titulo.Text = "Não deu para abrir o " + prog.Nome;
                detalhe.Text = e is System.IO.FileNotFoundException || e is System.IO.InvalidDataException ? e.Message : "Confira a internet e tente de novo.";
                barra.Visibility = Visibility.Collapsed;
                botao.Content = "Fechar";
                Show();
                await fechada.Task;
            }
            if (!fechada.Task.IsCompleted) Close();
        }

        void Mostrar(string texto, double x)
        {
            if (fechada.Task.IsCompleted) return;
            if (texto != null) titulo.Text = texto + " o " + prog.Nome + "…";
            detalhe.Text = (int)(x * 100) + "%";
            barra.Value = x;
        }

        void Botao_Click(object s, RoutedEventArgs e)
        {
            // "Abrir sem atualizar": cancela a busca e o programa abre na versão que já está no PC
            if (atualizador.Instalado && !Equals(botao.Content, "Fechar")) { cancelar.Cancel(); Hide(); }
            else Close();
        }
    }
}
