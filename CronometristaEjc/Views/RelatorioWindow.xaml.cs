using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Data;
using CronometristaEjc.Data;
using CronometristaEjc.Models;
using Microsoft.EntityFrameworkCore;

namespace CronometristaEjc.Views;

public partial class RelatorioWindow : Window
{
    public class Linha
    {
        public string Momento { get; set; } = "";
        public string Descricao { get; set; } = "";
        public string Responsavel { get; set; } = "";
        public string Previsto { get; set; } = "";
        public string Real { get; set; } = "";
        public string Atraso { get; set; } = "";
    }

    private readonly ObservableCollection<Linha> _linhas = new();
    private readonly string _nomeEvento;

    public RelatorioWindow(Evento evento)
    {
        InitializeComponent();
        _nomeEvento = evento.Nome;
        TxtTitulo.Text = $"Relatório — {evento.Nome}  ({evento.Data:dd/MM/yyyy})";

        Carregar(evento.Id);

        var view = CollectionViewSource.GetDefaultView(_linhas);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Linha.Momento)));
        Lista.ItemsSource = view;
    }

    private void Carregar(int eventoId)
    {
        using var db = new AppDbContext();
        var momentos = db.Momentos.Where(m => m.EventoId == eventoId)
            .OrderBy(m => m.Ordem).ToList();
        var ids = momentos.Select(m => m.Id).ToList();
        var atividades = db.Atividades.Include(a => a.Momento)
            .Where(a => ids.Contains(a.MomentoId)).ToList()
            .OrderBy(a => a.Momento!.Ordem).ThenBy(a => a.HrInicio).ToList();

        int atrasoTotal = 0, avulsos = 0;
        var tempoAvulso = TimeSpan.Zero;

        foreach (var a in atividades)
        {
            _linhas.Add(new Linha
            {
                Momento = a.Momento!.Nome,
                Descricao = a.DisplayDescricao,
                Responsavel = a.Responsavel ?? "",
                Previsto = $"{a.HrInicio:hh\\:mm\\:ss}–{a.HrTermino:hh\\:mm\\:ss}",
                Real = a.InicioReal is { } ir
                    ? $"{ir:HH\\:mm\\:ss}–{(a.FimReal is { } fr ? fr.ToString("HH:mm:ss") : "…")}"
                    : "não executada",
                Atraso = a.AtrasoDisplay
            });

            if (a.AtrasoSegundos is { } s) atrasoTotal += s;
            if (a.Tipo == TipoAtividade.Avulso) { avulsos++; tempoAvulso += a.Duracao; }
        }

        var sinal = atrasoTotal >= 0 ? "+" : "-";
        TxtResumo.Text =
            $"Atividades: {atividades.Count}   |   " +
            $"Atraso acumulado: {sinal}{TimeSpan.FromSeconds(Math.Abs(atrasoTotal)):hh\\:mm\\:ss}   |   " +
            $"Tempos avulsos: {avulsos} ({tempoAvulso:hh\\:mm\\:ss})";
    }

    private void Exportar_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"relatorio_{_nomeEvento}.csv",
            Filter = "CSV (*.csv)|*.csv"
        };
        if (dlg.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("Momento;Descricao;Responsavel;Previsto;Real;Atraso");
        foreach (var l in _linhas)
            sb.AppendLine($"{l.Momento};{l.Descricao};{l.Responsavel};{l.Previsto};{l.Real};{l.Atraso}");
        sb.AppendLine();
        sb.AppendLine($";{TxtResumo.Text}");

        File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        MessageBox.Show("Relatório exportado.", "Exportar");
    }
}
