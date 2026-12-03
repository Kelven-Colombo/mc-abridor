using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace MCLauncher
{
    /// <summary>Abre ou atualiza um programa. Só aparece se precisar baixar, se demorar ou se der erro.</summary>
    public partial class JanelaAbrir : Window
    {
        readonly Programa prog;
        readonly Atualizador atualizador;
        readonly CancellationTokenSource cancelar = new CancellationTokenSource();
        readonly TaskCompletionSource<bool> fechada = new TaskCompletionSource<bool>();
        /// <summary>false: só atualiza, sem abrir (botão "Atualizar" da janela inicial)</summary>
        readonly bool abrir;

        public JanelaAbrir(Programa p, bool abrir = true)
        {
            prog = p;
            this.abrir = abrir;
            atualizador = new Atualizador(p);
            InitializeComponent();
            Tema.Barra(this);
            titulo.Text = (abrir ? "Abrindo o " : "Atualizando o ") + p.Nome + "…";
            detalhe.Text = abrir ? "Procurando versão nova." : "Baixando a versão nova.";
            botao.Content = abrir && atualizador.Instalado ? "Abrir sem atualizar" : "Cancelar";
            Closed += (s, e) => { cancelar.Cancel(); fechada.TrySetResult(true); };
        }

        /// <summary>buscar = false: abre a versão que já está no PC (só baixa se não houver nenhuma).</summary>
        public async Task Executar(bool buscar = true)
        {
            var tarefa = atualizador.Preparar((t, x) => Dispatcher.BeginInvoke(new Action(() => Mostrar(t, x))), cancelar.Token, buscar);
            if (await Task.WhenAny(tarefa, Task.Delay(abrir ? 900 : 0)) != tarefa && !fechada.Task.IsCompleted) Show();
            try
            {
                var aviso = await tarefa;
                if (fechada.Task.IsCompleted) return; // fechou no X: desistiu
                if (!abrir)
                {
                    if (aviso != null) await Erro("Não deu para atualizar o " + prog.Nome, "Confira a internet e tente de novo.");
                    if (!fechada.Task.IsCompleted) Close();
                    return;
                }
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
                await Erro("Não deu para " + (abrir ? "abrir" : "atualizar") + " o " + prog.Nome,
                    e is System.IO.FileNotFoundException || e is System.IO.InvalidDataException ? e.Message : "Confira a internet e tente de novo.");
            }
            if (!fechada.Task.IsCompleted) Close();
        }

        Task Erro(string t, string d)
        {
            titulo.Text = t;
            detalhe.Text = d;
            barra.Visibility = Visibility.Collapsed;
            botao.Content = "Fechar";
            Show();
            return fechada.Task;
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
            if (abrir && atualizador.Instalado && !Equals(botao.Content, "Fechar")) { cancelar.Cancel(); Hide(); }
            else Close();
        }
    }
}
