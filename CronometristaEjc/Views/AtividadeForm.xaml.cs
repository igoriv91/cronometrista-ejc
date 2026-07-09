using System.Collections.Generic;
using System.Linq;
using System.Windows;
using CronometristaEjc.Models;

namespace CronometristaEjc.Views;

public partial class AtividadeForm : Window
{
    public Atividade Resultado { get; private set; }

    public AtividadeForm(IEnumerable<Momento> momentos, Atividade? existente = null, bool avulsoInicial = false)
    {
        InitializeComponent();
        CmbMomento.ItemsSource = momentos.ToList();

        Resultado = existente ?? new Atividade();

        if (existente != null)
        {
            CmbMomento.SelectedItem = CmbMomento.Items
                .Cast<Momento>().FirstOrDefault(m => m.Id == existente.MomentoId);
            RbAvulso.IsChecked = existente.Tipo == TipoAtividade.Avulso;
            RbNormal.IsChecked = existente.Tipo == TipoAtividade.Normal;
            TxtDescricao.Text = existente.Descricao;
            TxtResponsavel.Text = existente.Responsavel;
            TxtHrInicio.Text = existente.HrInicio.ToString();
            TxtDuracao.Text = existente.Duracao.ToString();
        }
        else
        {
            CmbMomento.SelectedIndex = 0;
            RbAvulso.IsChecked = avulsoInicial;
            RbNormal.IsChecked = !avulsoInicial;
        }

        AplicarTipo();
    }

    private void Header_Drag(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void Tipo_Changed(object sender, RoutedEventArgs e) => AplicarTipo();

    private void AplicarTipo()
    {
        if (!IsInitialized) return;
        var avulso = RbAvulso.IsChecked == true;
        var vis = avulso ? Visibility.Collapsed : Visibility.Visible;
        LblDescricao.Visibility = vis;
        TxtDescricao.Visibility = vis;
        LblResponsavel.Visibility = vis;
        TxtResponsavel.Visibility = vis;
    }

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        if (CmbMomento.SelectedItem is not Momento momento)
        {
            MessageBox.Show("Selecione um momento.");
            return;
        }
        if (!TimeSpan.TryParse(TxtHrInicio.Text, out var hrInicio))
        {
            MessageBox.Show("Hr. Início inválida. Use HH:MM:SS.");
            return;
        }
        if (!TimeSpan.TryParse(TxtDuracao.Text, out var duracao) || duracao <= TimeSpan.Zero)
        {
            MessageBox.Show("Duração inválida. Use HH:MM:SS maior que zero.");
            return;
        }

        var avulso = RbAvulso.IsChecked == true;
        if (!avulso && string.IsNullOrWhiteSpace(TxtDescricao.Text))
        {
            MessageBox.Show("Descrição obrigatória para atividade normal.");
            return;
        }

        Resultado.MomentoId = momento.Id;
        Resultado.Momento = null;   // não arrastar navegação para o SaveChanges
        Resultado.Tipo = avulso ? TipoAtividade.Avulso : TipoAtividade.Normal;
        Resultado.Descricao = avulso ? null : TxtDescricao.Text;
        Resultado.Responsavel = avulso ? null : TxtResponsavel.Text;
        Resultado.HrInicio = hrInicio;
        Resultado.Duracao = duracao;

        DialogResult = true;
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
