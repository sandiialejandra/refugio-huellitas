namespace RefugioMascotas.Web.Models;

public record PetDto(int Id, string Name, string Breed, int Age, string Type, string Description, decimal CuotaAdopcion);

public static class PetMapping
{
    public static PetDto ToDto(this Pet p) 
        => new(p.Id, p.Name, p.Breed, p.Age, p.Type, p.Description, p.CuotaAdopcion);
}