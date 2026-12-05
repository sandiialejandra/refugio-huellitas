using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Endpoints;

public static class PetEndpoints
{
    public static void MapPetEndpoints(this WebApplication app)
    {
        var mascotas = app.MapGroup("/api/mascotas");
        mascotas.MapGet("/", List);
        mascotas.MapGet("/{id:int}", Get);
        mascotas.MapPost("/", Create);
    }

    // Búsqueda
    static async Task<IResult> List(IPetRepository repo, string? busqueda)
    {
        var lista = await repo.ListAsync(busqueda);
        return TypedResults.Ok(lista.Select(p => p.ToDto())); 
    }

    // GET
    static async Task<IResult> Get(int id, IPetRepository repo)
    {
        var p = await repo.FindAsync(id);
        if (p is null || !p.Activo) return TypedResults.NotFound();
        return TypedResults.Ok(p.ToDto());      
    }

    // POST
    static async Task<IResult> Create(PetInput input, IPetRepository repo)
    {
        if (!Validation.TryValidate(input, out var errores))
            return TypedResults.ValidationProblem(errores);   

        var p = new Pet
        {
            Name = input.Name,
            Breed = input.Breed,
            Age = input.Age,
            Type = input.Type,
            Description = input.Description,
            CuotaAdopcion = input.CuotaAdopcion,
            CostoAtencion = input.CostoAtencion
        };
        await repo.AddAsync(p);
        return TypedResults.Created($"/api/mascotas/{p.Id}", p.ToDto()); 
    }
}