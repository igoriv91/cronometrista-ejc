using System.Windows;
using CronometristaEjc.Data;
using CronometristaEjc.Models;
using CronometristaEjc.Services;
using Microsoft.EntityFrameworkCore;

namespace CronometristaEjc;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        using var db = new AppDbContext();
        db.Database.Migrate();   // aplica migrações pendentes (cria o banco no 1º run)
        Seed(db);

        // Import headless: --import <caminho.csv> <nome do evento>
        var idx = Array.IndexOf(e.Args, "--import");
        if (idx >= 0 && idx + 2 < e.Args.Length)
        {
            var r = ImportService.ImportarCsv(e.Args[idx + 1], e.Args[idx + 2], DateTime.Today);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "ejc_import.txt"),
                $"Momentos={r.Momentos} Atividades={r.Atividades}");
            Shutdown();
        }
    }

    // Cria um evento exemplo com 4 momentos (como nos screenshots) no primeiro run.
    private static void Seed(AppDbContext db)
    {
        if (db.Eventos.Any()) return;

        var ev = new Evento { Nome = "EJC — Exemplo", Data = DateTime.Today };
        ev.Momentos.Add(new Momento { Nome = "Primeiro Momento", Subtitulo = "Sábado à tarde", Ordem = 1 });
        ev.Momentos.Add(new Momento { Nome = "Segundo Momento", Subtitulo = "Sábado à noite", Ordem = 2 });
        ev.Momentos.Add(new Momento { Nome = "Terceiro Momento", Subtitulo = "Domingo pela manhã", Ordem = 3 });
        ev.Momentos.Add(new Momento { Nome = "Quarto Momento", Subtitulo = "Domingo à tarde", Ordem = 4 });
        db.Eventos.Add(ev);
        db.SaveChanges();
    }
}
