using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using CronometristaEjc.Services;

namespace CronometristaEjc.Views;

public partial class TimerWindow : Window
{
    private readonly TimerService _svc = TimerService.Instance;
    private readonly DispatcherTimer _blink;
    private bool _blinkOn;

    public TimerWindow()
    {
        InitializeComponent();
        _blink = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _blink.Tick += (_, _) => Piscar();

        _svc.PropertyChanged += OnSvcChanged;
        Loaded += (_, _) => { MonitorService.PosicionarNoSegundoMonitor(this); Atualizar(); };
        Closed += (_, _) => _svc.PropertyChanged -= OnSvcChanged;
    }

    private void OnSvcChanged(object? sender, PropertyChangedEventArgs e) => Atualizar();

    private void Atualizar()
    {
        TxtTempo.Text = _svc.TempoRestanteFmt;

        if (string.IsNullOrWhiteSpace(_svc.Mensagem))
            OverlayMensagem.Visibility = Visibility.Collapsed;
        else
        {
            TxtMensagem.Text = _svc.Mensagem;
            OverlayMensagem.Visibility = Visibility.Visible;
        }

        if (_svc.Alerta && !_blink.IsEnabled) _blink.Start();
        else if (!_svc.Alerta && _blink.IsEnabled)
        {
            _blink.Stop();
            TxtTempo.Foreground = Brushes.White;
        }
    }

    // Pisca entre amarelo e vermelho para chamar atenção (item 2 — só visual).
    private void Piscar()
    {
        _blinkOn = !_blinkOn;
        TxtTempo.Foreground = _blinkOn ? Brushes.Red : Brushes.Yellow;
    }
}
