using Microsoft.EntityFrameworkCore;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Endpoints;

public static class IaEndpoints
{
    public static void MapIaEndpoints(this WebApplication app)
    {
        // Análisis de datos (gráficas)
        app.MapGet("/api/analisis", (AnalisisService analisis) => TypedResults.Ok(analisis.ObtenerResumen()));

        // Modelo de aprendizaje automático.
        app.MapGet("/api/prediccion/metricas", (ModeloAdopcion modelo) => TypedResults.Ok(modelo.Metricas));
        app.MapPost("/api/prediccion", Predecir);
        app.MapGet("/api/predicciones", ListarPredicciones);

        // Documentos (modelo local)
        app.MapGet("/api/documentos", (BaseConocimiento baseConocimiento) => TypedResults.Ok(baseConocimiento.Documentos()));
        app.MapPost("/api/documentos/preguntar", Preguntar);

        // Publicaciones (servicio de IA en línea por defecto)
        app.MapPost("/api/publicaciones", GenerarPublicacion);

        // Bitácora guardada en la base de datos
        app.MapGet("/api/consultas", ListarConsultas);
    }

    // POST /api/prediccion
    static async Task<IResult> Predecir(PrediccionInput input, ModeloAdopcion modelo, RefugioDB db, CancellationToken ct)
    {
        if (!Validation.TryValidate(input, out var errores))
            return TypedResults.ValidationProblem(errores);

        if (input.PetId is int petId)
        {
            var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId, ct);
            if (pet is null)
                return TypedResults.Problem(detail: $"La mascota {petId} no existe.", statusCode: 404, title: "Mascota no encontrada");
            input.Nombre ??= pet.Name;
        }

        var resultado = modelo.Predecir(input);

        var registro = new Prediccion
        {
            PetId = input.PetId,
            Nombre = input.Nombre,
            Tipo = input.Tipo!,
            Edad = input.Edad!.Value,
            Tamano = input.Tamano!,
            Esterilizado = input.Esterilizado,
            NecesidadesEspeciales = input.NecesidadesEspeciales,
            Cuota = input.Cuota!.Value,
            Probabilidad = resultado.Probabilidad,
            Clase = resultado.Clase
        };
        db.Predicciones.Add(registro);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(resultado with { PrediccionId = registro.Id });
    }

    // POST /api/documentos/preguntar
    static async Task<IResult> Preguntar(PreguntaInput input, AsistenteIA asistente, CancellationToken ct)
    {
        if (!Validation.TryValidate(input, out var errores))
            return TypedResults.ValidationProblem(errores);

        var resultado = await asistente.PreguntarAsync(input, ct);

        if (resultado.Error is not null)
        {
            // El modelo no respondió, pero se devuelven los pasajes recuperados como evidencia
            return TypedResults.Problem(
                detail: resultado.Error,
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "El modelo de lenguaje no está disponible",
                extensions: new Dictionary<string, object?>
                {
                    ["modelo"] = resultado.Modelo,
                    ["fuentes"] = resultado.Fuentes
                });
        }

        return TypedResults.Ok(resultado.Datos);
    }

    // POST /api/publicaciones
    static async Task<IResult> GenerarPublicacion(PublicacionInput input, RefugioDB db, AsistenteIA asistente, CancellationToken ct)
    {
        if (!Validation.TryValidate(input, out var errores))
            return TypedResults.ValidationProblem(errores);

        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PetId, ct);
        if (pet is null || !pet.Activo)
            return TypedResults.Problem(
                detail: $"La mascota {input.PetId} no existe o no está disponible.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Mascota no encontrada");

        var resultado = await asistente.GenerarPublicacionAsync(pet, input, ct);

        if (resultado.Error is not null)
            return TypedResults.Problem(
                detail: resultado.Error,
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "El servicio de IA no está disponible",
                extensions: new Dictionary<string, object?> { ["modelo"] = resultado.Modelo });

        return TypedResults.Ok(resultado.Datos);
    }

    // GET /api/consultas?tipo=Documentos&limite=20
    static async Task<IResult> ListarConsultas(RefugioDB db, string? tipo, int? limite)
    {
        var q = db.ConsultasIA.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tipo)) q = q.Where(c => c.Tipo == tipo);
        var lista = await q.OrderByDescending(c => c.Id).Take(Math.Clamp(limite ?? 50, 1, 200)).ToListAsync();
        return TypedResults.Ok(lista);
    }

    // GET /api/predicciones?limite=20
    static async Task<IResult> ListarPredicciones(RefugioDB db, int? limite)
    {
        var lista = await db.Predicciones.AsNoTracking()
            .OrderByDescending(p => p.Id)
            .Take(Math.Clamp(limite ?? 50, 1, 200))
            .ToListAsync();
        return TypedResults.Ok(lista);
    }
} 
