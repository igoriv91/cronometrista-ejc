using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CronometristaEjc.Data;
using CronometristaEjc.Models;
using Microsoft.EntityFrameworkCore;

namespace CronometristaEjc.ViewModels;

/// <summary>Etapas do fluxo guiado: escolher evento → configurar → operar.</summary>
public enum AppStep { Evento, Configuracao, Painel }

public class MainViewModel : ObservableObject
{
    public ObservableCollection<Evento> Eventos { get; } = new();
    public ObservableCollection<Momento> Momentos { get; } = new();
    public ObservableCollection<Atividade> Atividades { get; } = new();

    public ICollectionView AtividadesView { get; }

    public MainViewModel()
    {
        AtividadesView = CollectionViewSource.GetDefaultView(Atividades);
        // Agrupa por momento na grid (item: lista separada por momento).
        AtividadesView.GroupDescriptions.Add(new PropertyGroupDescription("Momento.Nome"));

        CarregarEventos();
    }

    // ---- Fluxo / etapa atual ----

    private AppStep _step = AppStep.Evento;
    public AppStep Step
    {
        get => _step;
        set
        {
            if (Set(ref _step, value))
            {
                OnPropertyChanged(nameof(EhEtapaEvento));
                OnPropertyChanged(nameof(EhEtapaConfig));
                OnPropertyChanged(nameof(EhEtapaPainel));
            }
        }
    }

    public bool EhEtapaEvento => Step == AppStep.Evento;
    public bool EhEtapaConfig => Step == AppStep.Configuracao;
    public bool EhEtapaPainel => Step == AppStep.Painel;

    // Selecionar um evento: se já está pronto vai direto ao controle,
    // senão abre a configuração. (EventoSelecionado dispara RecarregarConteudo,
    // então ConfigCompleta já reflete momentos/atividades deste evento.)
    public void AbrirEvento(Evento ev)
    {
        EventoSelecionado = ev;
        Step = ConfigCompleta ? AppStep.Painel : AppStep.Configuracao;
    }

    public void VoltarParaEventos() => Step = AppStep.Evento;
    public void IrParaConfiguracao() => Step = AppStep.Configuracao;
    public bool IrParaPainel()
    {
        if (!ConfigCompleta) return false;
        Step = AppStep.Painel;
        return true;
    }

    // ---- Checklist de configuração ----

    public int MomentosCount => Momentos.Count;
    public int AtividadesCount => Atividades.Count;
    public bool MomentosOk => Momentos.Count > 0;
    public bool AtividadesOk => Atividades.Count > 0;
    public bool ConfigCompleta => MomentosOk && AtividadesOk;

    private void NotificarChecklist()
    {
        OnPropertyChanged(nameof(MomentosCount));
        OnPropertyChanged(nameof(AtividadesCount));
        OnPropertyChanged(nameof(MomentosOk));
        OnPropertyChanged(nameof(AtividadesOk));
        OnPropertyChanged(nameof(ConfigCompleta));
    }

    private Evento? _eventoSelecionado;
    public Evento? EventoSelecionado
    {
        get => _eventoSelecionado;
        set { if (Set(ref _eventoSelecionado, value)) RecarregarConteudo(); }
    }

    private Atividade? _atividadeSelecionada;
    public Atividade? AtividadeSelecionada
    {
        get => _atividadeSelecionada;
        set => Set(ref _atividadeSelecionada, value);
    }

    public void CarregarEventos()
    {
        using var db = new AppDbContext();
        var lista = db.Eventos.OrderBy(e => e.Data).ToList();
        Eventos.Clear();
        foreach (var e in lista) Eventos.Add(e);
        // Não auto-seleciona: a etapa 1 (escolher evento) deve aparecer ao abrir.
    }

    public void RecarregarConteudo()
    {
        Momentos.Clear();
        Atividades.Clear();
        if (EventoSelecionado == null) return;

        using var db = new AppDbContext();
        var momentos = db.Momentos
            .Where(m => m.EventoId == EventoSelecionado.Id)
            .OrderBy(m => m.Ordem)
            .ToList();
        foreach (var m in momentos) Momentos.Add(m);

        var momentoIds = momentos.Select(m => m.Id).ToList();
        var atividades = db.Atividades
            .Include(a => a.Momento)
            .Where(a => momentoIds.Contains(a.MomentoId))
            .ToList()
            // ordena por momento e depois horário previsto
            .OrderBy(a => a.Momento!.Ordem)
            .ThenBy(a => a.HrInicio)
            .ThenBy(a => a.Ordem)
            .ToList();
        foreach (var a in atividades) Atividades.Add(a);

        AtividadesView.Refresh();
        NotificarChecklist();
    }

    // ---- Persistência ----

    public Evento CriarEvento(string nome, DateTime data)
    {
        using var db = new AppDbContext();
        var ev = new Evento { Nome = nome, Data = data };
        db.Eventos.Add(ev);
        db.SaveChanges();
        CarregarEventos();
        EventoSelecionado = Eventos.FirstOrDefault(e => e.Id == ev.Id);
        return ev;
    }

    public void SalvarAtividade(Atividade a)
    {
        using var db = new AppDbContext();
        if (a.Id == 0) db.Atividades.Add(a);
        else db.Atividades.Update(a);
        db.SaveChanges();
        RecarregarConteudo();
    }

    public void RemoverAtividade(Atividade a)
    {
        using var db = new AppDbContext();
        db.Atividades.Remove(new Atividade { Id = a.Id });
        db.SaveChanges();
        RecarregarConteudo();
    }

    // Desloca o Hr. Início das atividades informadas pelo atraso (segundos).
    public void AplicarPropagacao(IEnumerable<Atividade> alvo, int segundos)
    {
        var delta = TimeSpan.FromSeconds(segundos);
        var ids = alvo.Select(a => a.Id).ToList();
        using var db = new AppDbContext();
        var atividades = db.Atividades.Where(a => ids.Contains(a.Id)).ToList();
        foreach (var a in atividades)
            a.HrInicio += delta;
        db.SaveChanges();
        RecarregarConteudo();
    }

    public void SalvarMomentos(IEnumerable<Momento> momentos, IEnumerable<int> removidosIds)
    {
        using var db = new AppDbContext();
        foreach (var id in removidosIds)
            db.Momentos.Remove(new Momento { Id = id });
        foreach (var m in momentos)
        {
            if (m.Id == 0) db.Momentos.Add(m);
            else db.Momentos.Update(m);
        }
        db.SaveChanges();
        RecarregarConteudo();
    }
}
