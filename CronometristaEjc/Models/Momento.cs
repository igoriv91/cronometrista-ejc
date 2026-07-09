namespace CronometristaEjc.Models;

public class Momento
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public Evento? Evento { get; set; }

    public string Nome { get; set; } = "";        // "Primeiro Momento"
    public string Subtitulo { get; set; } = "";    // "Sábado à tarde"
    public int Ordem { get; set; }

    public List<Atividade> Atividades { get; set; } = new();
}
