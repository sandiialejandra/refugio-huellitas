using System.ComponentModel.DataAnnotations;

namespace RefugioMascotas.Web.Models;

public class ConsultaIA
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string Tipo { get; set; } = string.Empty; 
    public string Entrada { get; set; } = string.Empty;
    public string Respuesta { get; set; } = string.Empty;
    public string? Fuentes { get; set; } 
    public string Modelo { get; set; } = string.Empty;
    public int DuracionMs { get; set; }
    public bool Exitosa { get; set; }
    public int? PetId { get; set; }
}

public class Prediccion
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public int? PetId { get; set; }
    public string? Nombre { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Edad { get; set; }
    public string Tamano { get; set; } = string.Empty;
    public bool Esterilizado { get; set; }
    public bool NecesidadesEspeciales { get; set; }
    public decimal Cuota { get; set; }
    public double Probabilidad { get; set; }
    public string Clase { get; set; } = string.Empty;
}

public class PrediccionInput
{
    public int? PetId { get; set; }

    [StringLength(100, ErrorMessage = "El nombre no puede pasar de 100 caracteres.")]
    public string? Nombre { get; set; }

    [Required(ErrorMessage = "El tipo es obligatorio.")]
    [RegularExpression("^(Perro|Gato)$", ErrorMessage = "El tipo debe ser Perro o Gato.")]
    public string? Tipo { get; set; }

    [Required(ErrorMessage = "La edad es obligatoria.")]
    [Range(0, 25, ErrorMessage = "La edad debe estar entre 0 y 25 años.")]
    public int? Edad { get; set; }

    [Required(ErrorMessage = "La talla es obligatoria.")]
    [RegularExpression("^(Chico|Mediano|Grande)$", ErrorMessage = "La talla debe ser Chico, Mediano o Grande.")]
    public string? Tamano { get; set; }

    public bool Esterilizado { get; set; }

    public bool NecesidadesEspeciales { get; set; }

    [Required(ErrorMessage = "La cuota es obligatoria.")]
    [Range(0, 10000, ErrorMessage = "La cuota debe estar entre 0 y 10,000.")]
    public decimal? Cuota { get; set; }
}

public class PreguntaInput
{
    [Required(ErrorMessage = "Escribe una pregunta.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "La pregunta debe tener entre 5 y 500 caracteres.")]
    public string? Pregunta { get; set; }

    [RegularExpression("^(local|enlinea)$", ErrorMessage = "El modelo debe ser 'local' o 'enlinea'.")]
    public string? Modelo { get; set; } = "local";
}

public class PublicacionInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una mascota.")]
    public int PetId { get; set; }

    [RegularExpression("^(Tierno|Divertido|Formal)$", ErrorMessage = "El tono debe ser Tierno, Divertido o Formal.")]
    public string? Tono { get; set; } = "Tierno";

    [RegularExpression("^(local|enlinea)$", ErrorMessage = "El modelo debe ser 'local' o 'enlinea'.")]
    public string? Modelo { get; set; } = "enlinea";
}

// Respuesta API
public record FuenteDto(
    string Etiqueta, 
    int FragmentoId,
    string Documento,
    string TituloDocumento,
    string Seccion,
    string Subseccion,
    string Lineas,
    string Texto,
    string? OracionClave,
    double Puntaje,
    bool Citado); 

public record PreguntaRespuestaDto(
    int ConsultaId,
    string Pregunta,
    string Respuesta,
    bool Encontrado,
    string Modelo,
    int DuracionMs,
    IReadOnlyList<FuenteDto> Fuentes);

public record PublicacionDto(
    int ConsultaId,
    int PetId,
    string Mascota,
    string Texto,
    string Modelo,
    int DuracionMs,
    int Palabras,
    bool MencionaNombre,
    bool LongitudAdecuada);
