using CronometristaEjc.Models;
using Microsoft.EntityFrameworkCore;

namespace CronometristaEjc.Data;

public class AppDbContext : DbContext
{
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Momento> Momentos => Set<Momento>();
    public DbSet<Atividade> Atividades => Set<Atividade>();

    public static string DbPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CronometristaEjc");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "cronometrista.db");
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Momento>()
            .HasOne(m => m.Evento)
            .WithMany(e => e.Momentos)
            .HasForeignKey(m => m.EventoId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<Atividade>()
            .HasOne(a => a.Momento)
            .WithMany(m => m.Atividades)
            .HasForeignKey(a => a.MomentoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
