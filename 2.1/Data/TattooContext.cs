using Microsoft.EntityFrameworkCore;
using TattooStudio.API.Models;

namespace TattooStudio.API.Data;

public class TattooContext : DbContext
{
    public TattooContext(DbContextOptions<TattooContext> options) : base(options) { }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Master> Masters => Set<Master>();
    public DbSet<Style> Styles => Set<Style>();
    public DbSet<MasterStyle> MasterStyles => Set<MasterStyle>();
    public DbSet<Sketch> Sketches => Set<Sketch>();
    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Composite PK для junction table (Майстер-Стиль)
        modelBuilder.Entity<MasterStyle>()
            .HasKey(ms => new { ms.MasterId, ms.StyleId });

        modelBuilder.Entity<MasterStyle>()
            .HasOne(ms => ms.Master)
            .WithMany(m => m.MasterStyles)
            .HasForeignKey(ms => ms.MasterId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MasterStyle>()
            .HasOne(ms => ms.Style)
            .WithMany(s => s.MasterStyles)
            .HasForeignKey(ms => ms.StyleId)
            .OnDelete(DeleteBehavior.Cascade);

        // Session → Sketch 
        modelBuilder.Entity<Session>()
            .HasOne(s => s.Sketch)
            .WithMany(sk => sk.Sessions)
            .HasForeignKey(s => s.SketchId)
            .OnDelete(DeleteBehavior.Restrict);

        // Session → Client 
        modelBuilder.Entity<Session>()
            .HasOne(s => s.Client)
            .WithMany(c => c.Sessions)
            .HasForeignKey(s => s.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Session → Master 
        modelBuilder.Entity<Session>()
            .HasOne(s => s.Master)
            .WithMany(m => m.Sessions)
            .HasForeignKey(s => s.MasterId)
            .OnDelete(DeleteBehavior.Restrict);

        // Перевірка допустимих статусів на рівні БД 
        modelBuilder.Entity<Session>()
        .HasCheckConstraint(
        "CK_Session_Status",
        "\"Status\" IN ('Pending', 'Confirmed', 'Cancelled', 'Completed')"
    );

        // Наповнення бази даних (Seed data)
        modelBuilder.Entity<Style>().HasData(
            new Style { Id = 1, Name = "Traditional", Description = "Класичний американський стиль" },
            new Style { Id = 2, Name = "Realism", Description = "Реалістичне зображення" },
            new Style { Id = 3, Name = "Geometric", Description = "Геометричні фігури та патерни" }
        );

        modelBuilder.Entity<Master>().HasData(
            new Master { Id = 1, Name = "Олег Мартиненко", Phone = "+380501234567", Experience = 7 },
            new Master { Id = 2, Name = "Анна Коваль", Phone = "+380677654321", Experience = 4 }
        );

        modelBuilder.Entity<MasterStyle>().HasData(
            new MasterStyle { MasterId = 1, StyleId = 1 },
            new MasterStyle { MasterId = 1, StyleId = 2 },
            new MasterStyle { MasterId = 2, StyleId = 2 },
            new MasterStyle { MasterId = 2, StyleId = 3 }
        );
    }
}