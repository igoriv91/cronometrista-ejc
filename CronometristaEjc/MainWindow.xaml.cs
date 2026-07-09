using System.Windows;
using CronometristaEjc.Models;
using CronometristaEjc.Services;
using CronometristaEjc.ViewModels;
using CronometristaEjc.Views;

namespace CronometristaEjc;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private readonly TimerService _svc = TimerService.Instance;
    private TimerWindow? _timerWindow;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;

        _svc.PropertyChanged += (_, _) => AtualizarEstado();
        _svc.AtividadeFinalizada += OnAtividadeFinalizada;
        AtualizarEstado();
    }

    private void AtualizarEstado() =>
        Dispatcher.Invoke(() =>
        {
            TxtCronometro.Text = _svc.TempoRestanteFmt;
            TxtEstado.Text = $"Estado: {_svc.Estado}";
            TxtAtual.Text = _svc.AtividadeAtual is { } a ? a.DisplayDescricao : "—";
        });

    // ---- Etapa 1: Evento ----

    private void NovoEvento_Click(object sender, RoutedEventArgs e)
    {
        var nome = PromptDialog.Ask(this, "Novo evento", "Nome do evento",
            "EJC " + DateTime.Now.Year, okText: "Criar");
        if (string.IsNullOrWhiteSpace(nome)) return;
        var ev = _vm.CriarEvento(nome, DateTime.Today);
        _vm.AbrirEvento(ev);   // já entra na configuração do evento novo
    }

    private void AbrirEvento_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Evento ev) _vm.AbrirEvento(ev);
    }

    private void EventoCard_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_vm.EventoSelecionado is { } ev) _vm.AbrirEvento(ev);
    }

    private void TrocarEvento_Click(object sender, RoutedEventArgs e) => _vm.VoltarParaEventos();

    // ---- Navegação entre etapas ----

    private void IrPainel_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.IrParaPainel())
            MessageBox.Show("Cadastre ao menos um momento e uma atividade antes de iniciar.");
    }

    private void VoltarConfig_Click(object sender, RoutedEventArgs e) => _vm.IrParaConfiguracao();

    // ---- Momentos ----

    private void Momentos_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.EventoSelecionado is not { } ev)
        {
            MessageBox.Show("Crie/selecione um evento primeiro.");
            return;
        }
        var dlg = new MomentosWindow(ev.Id, _vm.Momentos) { Owner = this };
        if (dlg.ShowDialog() == true)
            _vm.SalvarMomentos(dlg.Momentos, dlg.RemovidosIds);
    }

    // ---- Atividades ----

    private void NovaAtividade_Click(object sender, RoutedEventArgs e) => AbrirForm(avulso: false);
    private void NovoAvulso_Click(object sender, RoutedEventArgs e) => AbrirForm(avulso: true);

    private void AbrirForm(bool avulso)
    {
        if (_vm.Momentos.Count == 0)
        {
            MessageBox.Show("Cadastre ao menos um momento (botão Momentos...).");
            return;
        }
        var dlg = new AtividadeForm(_vm.Momentos, avulsoInicial: avulso) { Owner = this };
        if (dlg.ShowDialog() == true)
            _vm.SalvarAtividade(dlg.Resultado);
    }

    private void Editar_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AtividadeSelecionada is not { } a) return;
        var dlg = new AtividadeForm(_vm.Momentos, existente: a) { Owner = this };
        if (dlg.ShowDialog() == true)
            _vm.SalvarAtividade(dlg.Resultado);
    }

    private void Remover_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AtividadeSelecionada is not { } a) return;
        if (MessageBox.Show("Remover atividade selecionada?", "Confirmar",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            _vm.RemoverAtividade(a);
    }

    // ---- Cronômetro ----

    private void AbrirTimer_Click(object sender, RoutedEventArgs e)
    {
        if (_timerWindow is { IsLoaded: true }) { _timerWindow.Activate(); return; }
        _timerWindow = new TimerWindow();
        _timerWindow.Closed += (_, _) => _timerWindow = null;
        _timerWindow.Show();
    }

    private void Comecar_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AtividadeSelecionada is not { } a)
        {
            MessageBox.Show("Selecione uma atividade na lista.");
            return;
        }
        if (_timerWindow is not { IsLoaded: true }) AbrirTimer_Click(sender, e);
        _svc.Comecar(a);
    }

    private void Pausar_Click(object sender, RoutedEventArgs e)
    {
        if (_svc.Estado == EstadoTimer.Rodando) _svc.Pausar();
        else _svc.Retomar();
    }

    private void Parar_Click(object sender, RoutedEventArgs e) => _svc.Parar();

    private void Aviso_Click(object sender, RoutedEventArgs e)
    {
        var texto = PromptDialog.Ask(this, "Aviso",
            "Mensagem para a tela do cronômetro (vazio limpa):",
            _svc.Mensagem ?? "", multiline: true, okText: "Enviar");
        if (texto == null) return;   // cancelou → não altera
        _svc.Mensagem = string.IsNullOrWhiteSpace(texto) ? null : texto;
    }

    private void Alerta_Click(object sender, RoutedEventArgs e) => _svc.Alerta = !_svc.Alerta;

    private void Importar_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dlg.ShowDialog() != true) return;

        var nome = PromptDialog.Ask(this, "Importar cronograma",
            "Nome do evento a criar", "EJC", okText: "Importar");
        if (string.IsNullOrWhiteSpace(nome)) return;

        try
        {
            var r = Services.ImportService.ImportarCsv(dlg.FileName, nome, DateTime.Today);
            _vm.CarregarEventos();
            _vm.EventoSelecionado = _vm.Eventos.LastOrDefault();
            MessageBox.Show($"Importado: {r.Momentos} momentos, {r.Atividades} atividades.", "Importar");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Falha ao importar: {ex.Message}", "Erro");
        }
    }

    private void Relatorio_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.EventoSelecionado is not { } ev)
        {
            MessageBox.Show("Selecione um evento.");
            return;
        }
        new RelatorioWindow(ev) { Owner = this }.ShowDialog();
    }

    private void SalvarObs_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AtividadeSelecionada is { } a) _vm.SalvarAtividade(a);
    }

    private void OnAtividadeFinalizada(Atividade a)
    {
        // grava atraso/fim real calculados no TimerService
        _vm.SalvarAtividade(a);
        Dispatcher.Invoke(() =>
        {
            MessageBox.Show($"Atividade finalizada.\nAtraso: {a.AtrasoDisplay}", "Finalizada");
            SugerirPropagacao(a);
        });
    }

    // Propagação (item 3): sugere deslocar o Hr. Início das próximas atividades
    // do mesmo momento pelo atraso apurado — usuário confirma, não é automático.
    private void SugerirPropagacao(Atividade finalizada)
    {
        var seg = finalizada.AtrasoSegundos ?? 0;
        if (seg == 0) return;

        var proximas = _vm.Atividades
            .Where(x => x.MomentoId == finalizada.MomentoId
                        && x.Id != finalizada.Id
                        && x.HrInicio > finalizada.HrInicio)
            .OrderBy(x => x.HrInicio)
            .ToList();
        if (proximas.Count == 0) return;

        var delta = TimeSpan.FromSeconds(seg);
        var sinal = seg > 0 ? "+" : "-";
        var prev = proximas.First();
        var msg = $"Atraso de {sinal}{TimeSpan.FromSeconds(Math.Abs(seg)):hh\\:mm\\:ss}.\n" +
                  $"Deslocar o horário de início de {proximas.Count} atividade(s) seguinte(s) deste momento?\n\n" +
                  $"Ex.: {prev.DisplayDescricao}  {prev.HrInicio:hh\\:mm\\:ss} → {(prev.HrInicio + delta):hh\\:mm\\:ss}";

        if (MessageBox.Show(msg, "Ajustar programação", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            _vm.AplicarPropagacao(proximas, seg);
    }
}
