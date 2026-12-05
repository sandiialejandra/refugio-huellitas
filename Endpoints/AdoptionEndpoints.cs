using System.Runtime.CompilerServices;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Endpoints;

public record AdoptionDto(int Id, DateTime Fecha, string PetName, string AdopterName, int AccessoryKitCount, decimal Total);

public static class AdoptionEndpoints
{
    const decimal PrecioKit = 250;

    public static void MapAdoptionEndpoints(this WebApplication app)
        => app.MapPost("/api/adopciones", Register);

    static async Task<IResult> Register(AdoptionInput input, RefugioDB db)
    {
        if (!Validation.TryValidate(input, out var errores))
        {
            return TypedResults.ValidationProblem(errores);
        }

        var pet = await db.Pets.FindAsync(input.PetId);
        if (pet is null || !pet.Activo)
        {
            return TypedResults.BadRequest(
                $"La mascota {input.PetId} no existe o no está disponible.");
        }

        var adoption = new Adoption
        {
            PetId = pet.Id,
            AdopterName = input.AdopterName,
            AccessoryKitCount = input.AccessoryKitCount,
            CuotaAdopcion = pet.CuotaAdopcion,
            PrecioKit = PrecioKit
        };
        adoption.Total = adoption.CuotaAdopcion + adoption.PrecioKit * adoption.AccessoryKitCount;

        db.Adoptions.Add(adoption);
        await db.SaveChangesAsync();

        return TypedResults.Created($"/api/adopciones/{adoption.Id}",
            new AdoptionDto(adoption.Id, adoption.Fecha, pet.Name,
                adoption.AdopterName, adoption.AccessoryKitCount, adoption.Total));
    }
}