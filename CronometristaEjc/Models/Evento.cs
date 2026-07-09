namespace CronometristaEjc.Models;

public class Evento
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public DateTime Data { get; set; }

    public List<Momento> Momentos { get; set; } = new();
}
