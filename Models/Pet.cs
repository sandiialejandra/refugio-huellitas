namespace RefugioMascotas.Web.Models;

public class Pet
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal CuotaAdopcion { get; set; }
    public decimal CostoAtencion { get; set; }
    public bool Activo { get; set; } = true;
} 