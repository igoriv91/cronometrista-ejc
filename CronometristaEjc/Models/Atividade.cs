using System.ComponentModel.DataAnnotations.Schema;

namespace CronometristaEjc.Models;

public class Atividade
{
    public int Id { get; set; }
    public int MomentoId { get; set; }
    public Momento? Momento { get; set; }

    public int Ordem { get; set; }
    public TipoAtividade Tipo { get; set; } = TipoAtividade.Normal;

    public string? Descricao { get; set; }     // null se Avulso
    public string? Responsavel { get; set; }   // null se Avulso

    public TimeSpan HrInicio { get; set; }     // horário previsto
    public TimeSpan Duracao { get; set; }

    // runtime — gravados ao cronometrar
    public DateTime? InicioReal { get; set; }
    public DateTime? FimReal { get; set; }
    public int? AtrasoSegundos { get; set; }   // calculado ao finalizar
    public string? Observacoes { get; set; }

    // calculado, não persiste
    [NotMapped]
    public TimeSpan HrTermino => HrInicio + Duracao;

    [NotMapped]
    public string DisplayDescricao =>
        Tipo == TipoAtividade.Avulso ? "⏱ Tempo avulso" : (Descricao ?? "");

    [NotMapped]
    public string AtrasoDisplay =>
        AtrasoSegundos == null ? "" :
        AtrasoSegundos.Value == 0 ? "no horário" :
        AtrasoSegundos.Value > 0 ? $"+{TimeSpan.FromSeconds(AtrasoSegundos.Value):hh\\:mm\\:ss} atrasado"
                                 : $"-{TimeSpan.FromSeconds(-AtrasoSegundos.Value):hh\\:mm\\:ss} adiantado";
}
