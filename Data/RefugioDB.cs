using Microsoft.EntityFrameworkCore;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Data;

public class RefugioDB(DbContextOptions<RefugioDB> options) : DbContext(options)
{
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Adoption> Adoptions => Set<Adoption>();
    public DbSet<ConsultaIA> ConsultasIA => Set<ConsultaIA>();
    public DbSet<Prediccion> Predicciones => Set<Prediccion>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Pet>().HasKey(p => p.Id);
        mb.Entity<Pet>().Property(p => p.Name).HasMaxLength(100);
        mb.Entity<Pet>().Property(p => p.Breed).HasMaxLength(100);
        mb.Entity<Pet>().Property(p => p.Type).HasMaxLength(50);
        mb.Entity<Pet>().Property(p => p.Description).HasMaxLength(255);
        mb.Entity<Pet>().Property(p => p.CuotaAdopcion).HasPrecision(10, 2);
        mb.Entity<Pet>().Property(p => p.CostoAtencion).HasPrecision(10, 2);
        mb.Entity<Pet>().HasIndex(p => p.Name);
        mb.Entity<Adoption>().Property(a => a.AdopterName).HasMaxLength(100);
        mb.Entity<Adoption>().Property(a => a.CuotaAdopcion).HasPrecision(10, 2);
        mb.Entity<Adoption>().Property(a => a.PrecioKit).HasPrecision(10, 2);
        mb.Entity<Adoption>().Property(a => a.Total).HasPrecision(12, 2);
        mb.Entity<Adoption>().HasOne(a => a.Pet).WithMany().HasForeignKey(a => a.PetId);

        // Bitácora de consultas a los modelos de IA
        mb.Entity<ConsultaIA>().ToTable("ConsultasIA");
        mb.Entity<ConsultaIA>().Property(c => c.Tipo).HasMaxLength(30);
        mb.Entity<ConsultaIA>().Property(c => c.Entrada).HasMaxLength(500);
        mb.Entity<ConsultaIA>().Property(c => c.Modelo).HasMaxLength(150);
        mb.Entity<ConsultaIA>().HasIndex(c => c.Fecha);

        // Predicciones del modelo de aprendizaje automático
        mb.Entity<Prediccion>().ToTable("Predicciones");
        mb.Entity<Prediccion>().Property(p => p.Nombre).HasMaxLength(100);
        mb.Entity<Prediccion>().Property(p => p.Tipo).HasMaxLength(10);
        mb.Entity<Prediccion>().Property(p => p.Tamano).HasMaxLength(10);
        mb.Entity<Prediccion>().Property(p => p.Clase).HasMaxLength(60);
        mb.Entity<Prediccion>().Property(p => p.Cuota).HasPrecision(10, 2);
        mb.Entity<Prediccion>().HasIndex(p => p.Fecha);

        mb.Entity<Pet>().HasData(
            new Pet { Id = 1, Name = "Canela", Breed = "Beagle", Age = 3, Type = "Perro", Description = "Adoptada en campaña de Noviembre.", CuotaAdopcion = 500m, CostoAtencion = 1200m },
            new Pet { Id = 2, Name = "Nube", Breed = "Angora", Age = 2, Type = "Gato", Description = "Blanca y muy tranquila.", CuotaAdopcion = 350m, CostoAtencion = 800m },
            new Pet { Id = 3, Name = "Bruno", Breed = "Labrador", Age = 4, Type = "Perro", Description = "Noble y obediente.", CuotaAdopcion = 600m, CostoAtencion = 1500m },
            new Pet { Id = 4, Name = "Pelusa", Breed = "Maine Coon", Age = 1, Type = "Gato", Description = "Grande, peluda y juguetona.", CuotaAdopcion = 400m, CostoAtencion = 900m },
            new Pet { Id = 5, Name = "Coco", Breed = "Chihuahua", Age = 6, Type = "Perro", Description = "Pequeño pero valiente.", CuotaAdopcion = 300m, CostoAtencion = 700m },
            new Pet { Id = 6, Name = "Lola", Breed = "Poodle", Age = 5, Type = "Perro", Description = "En tratamiento veterinario.", CuotaAdopcion = 450m, CostoAtencion = 2500m, Activo = false },
            new Pet { Id = 7, Name = "Toby", Breed = "Bengalí", Age = 3, Type = "Gato", Description = "Ya fue adoptado.", CuotaAdopcion = 550m, CostoAtencion = 1000m, Activo = false }
        );
    }
}