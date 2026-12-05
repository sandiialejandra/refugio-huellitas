namespace RefugioMascotas.Web.Models;

public class Adoption
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string AdopterName { get; set; } = string.Empty;

    public int PetId { get; set; } 
    public Pet? Pet { get; set; }

    public int AccessoryKitCount { get; set; }
    public decimal CuotaAdopcion { get; set; }   
    public decimal PrecioKit { get; set; }
    public decimal Total { get; set; }
}