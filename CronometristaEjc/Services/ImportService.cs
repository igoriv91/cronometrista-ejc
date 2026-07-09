using System.Text;
using CronometristaEjc.Data;
using CronometristaEjc.Models;

namespace CronometristaEjc.Services;

/// <summary>
/// Importa um cronograma de CSV (;) e cria um Evento completo com momentos e atividades.
/// Colunas: Momento;Subtitulo;Ordem;HrInicio;Duracao;Descricao;Responsavel
/// </summary>
public static class ImportService
{
    public record Resultado(int Momentos, int Atividades);

    public static Resultado ImportarCsv(string caminho, string nomeEvento, DateTime data)
    {
        var linhas = File.ReadAllLines(caminho, Encoding.UTF8);
        if (linhas.Length <= 1) throw new InvalidOperationException("CSV vazio.");

        using var db = new AppDbContext();
        var evento = new Evento { Nome = nomeEvento, Data = data };

        // momentos únicos por Ordem (mantém nome/subtítulo da primeira ocorrência)
        var momentosPorOrdem = new Dictionary<int, Momento>();
        int nAtiv = 0;

        foreach (var linha in linhas.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(linha)) continue;
            var c = linha.Split(';');
            if (c.Length < 7) continue;

            var mnome = c[0].Trim();
            var msub = c[1].Trim();
            if (!int.TryParse(c[2].Trim(), out var mordem)) continue;
            if (!TimeSpan.TryParse(c[3].Trim(), out var hrInicio)) continue;
            if (!TimeSpan.TryParse(c[4].Trim(), out var duracao)) continue;
            var desc = c[5].Trim();
            var resp = c[6].Trim();

            if (!momentosPorOrdem.TryGetValue(mordem, out var momento))
            {
                momento = new Momento { Nome = mnome, Subtitulo = msub, Ordem = mordem };
                momentosPorOrdem[mordem] = momento;
                evento.Momentos.Add(momento);
            }

            momento.Atividades.Add(new Atividade
            {
                Tipo = string.IsNullOrEmpty(desc) ? TipoAtividade.Avulso : TipoAtividade.Normal,
                Descricao = string.IsNullOrEmpty(desc) ? null : desc,
                Responsavel = string.IsNullOrEmpty(resp) ? null : resp,
                HrInicio = hrInicio,
                Duracao = duracao,
                Ordem = ++nAtiv
            });
        }

        db.Eventos.Add(evento);
        db.SaveChanges();
        return new Resultado(momentosPorOrdem.Count, nAtiv);
    }
}
