using System.ComponentModel.DataAnnotations;

namespace RefugioMascotas.Web.Endpoints;

public static class Validation
{
    public static bool TryValidate(object modelo, out Dictionary<string, string[]> errores)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo),
            resultados, validateAllProperties: true);

        errores = resultados
            .GroupBy(e => e.MemberNames.FirstOrDefault() ?? "")
            .ToDictionary(g => g.Key,
                          g => g.Select(e => e.ErrorMessage ?? "").ToArray()); 

        return errores.Count == 0;
    }
} 