using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using CronometristaEjc.Models;

namespace CronometristaEjc.Services;

public enum EstadoTimer { Parado, Rodando, Pausado }

/// <summary>
/// Coração do cronômetro. Singleton compartilhado entre MainWindow (comanda)
/// e TimerWindow (observa). Comunicação só via PropertyChanged.
/// </summary>
public sealed class TimerService : INotifyPropertyChanged
{
    public static TimerService Instance { get; } = new();

    private readonly DispatcherTimer _timer;

    private TimerService()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
    }

    private Atividade? _atividadeAtual;
    public Atividade? AtividadeAtual
    {
        get => _atividadeAtual;
        private set { _atividadeAtual = value; OnChanged(); }
    }

    private TimeSpan _tempoRestante;
    public TimeSpan TempoRestante
    {
        get => _tempoRestante;
        private set { _tempoRestante = value; OnChanged(); OnChanged(nameof(TempoRestanteFmt)); }
    }

    public string TempoRestanteFmt =>
        $"{(int)_tempoRestante.TotalHours}:{_tempoRestante.Minutes:D2}:{_tempoRestante.Seconds:D2}";

    private EstadoTimer _estado = EstadoTimer.Parado;
    public EstadoTimer Estado
    {
        get => _estado;
        private set { _estado = value; OnChanged(); }
    }

    private string? _mensagem;
    public string? Mensagem
    {
        get => _mensagem;
        set { _mensagem = value; OnChanged(); }
    }

    private bool _alerta;
    public bool Alerta
    {
        get => _alerta;
        set { _alerta = value; OnChanged(); }
    }

    // Início real registrado ao Começar; usado no cálculo de atraso.
    public DateTime? InicioReal { get; private set; }

    /// <summary>Disparado ao finalizar — MainWindow persiste no banco.</summary>
    public event Action<Atividade>? AtividadeFinalizada;

    public void Comecar(Atividade atividade)
    {
        AtividadeAtual = atividade;
        TempoRestante = atividade.Duracao;
        InicioReal = DateTime.Now;
        atividade.InicioReal = InicioReal;
        Alerta = false;
        Estado = EstadoTimer.Rodando;
        _timer.Start();
    }

    public void Pausar()
    {
        if (Estado != EstadoTimer.Rodando) return;
        _timer.Stop();
        Estado = EstadoTimer.Pausado;
    }

    public void Retomar()
    {
        if (Estado != EstadoTimer.Pausado) return;
        Estado = EstadoTimer.Rodando;
        _timer.Start();
    }

    public void Parar()
    {
        _timer.Stop();
        var atividade = AtividadeAtual;
        if (atividade != null)
        {
            atividade.FimReal = DateTime.Now;
            // Atraso = FimReal (hora do dia) - HrTermino previsto, em segundos.
            var fimHora = atividade.FimReal.Value.TimeOfDay;
            atividade.AtrasoSegundos = (int)(fimHora - atividade.HrTermino).TotalSeconds;
            AtividadeFinalizada?.Invoke(atividade);
        }
        Estado = EstadoTimer.Parado;
        Alerta = false;
    }

    private void Tick()
    {
        TempoRestante = TempoRestante - TimeSpan.FromSeconds(1);
        if (TempoRestante <= TimeSpan.Zero)
        {
            TempoRestante = TimeSpan.Zero;
            Alerta = true;          // pisca — tempo esgotado
            _timer.Stop();
            Estado = EstadoTimer.Pausado; // aguarda usuário Parar/Finalizar
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
