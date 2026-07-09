using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CronometristaEjc.Models;

namespace CronometristaEjc.Views;

public partial class MomentosWindow : Window
{
    private readonly int _eventoId;
    public ObservableCollection<Momento> Momentos { get; } = new();
    public List<int> RemovidosIds { get; } = new();

    public MomentosWindow(int eventoId, IEnumerable<Momento> existentes)
    {
        InitializeComponent();
        _eventoId = eventoId;
        foreach (var m in existentes.OrderBy(m => m.Ordem))
            Momentos.Add(new Momento
            {
                Id = m.Id, EventoId = m.EventoId,
                Nome = m.Nome, Subtitulo = m.Subtitulo, Ordem = m.Ordem
            });
        Grid.ItemsSource = Momentos;
    }

    private void Header_Drag(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void Adicionar_Click(object sender, RoutedEventArgs e)
    {
        var ordem = Momentos.Count == 0 ? 1 : Momentos.Max(m => m.Ordem) + 1;
        Momentos.Add(new Momento { EventoId = _eventoId, Nome = "Novo momento", Ordem = ordem });
    }

    private void Remover_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Momento m) return;
        if (m.Id != 0) RemovidosIds.Add(m.Id);
        Momentos.Remove(m);
    }

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        Grid.CommitEdit();
        if (Momentos.Any(m => string.IsNullOrWhiteSpace(m.Nome)))
        {
            MessageBox.Show("Todo momento precisa de um nome.");
            return;
        }
        DialogResult = true;
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
