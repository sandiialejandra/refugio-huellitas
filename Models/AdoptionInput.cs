using System.ComponentModel.DataAnnotations;

namespace RefugioMascotas.Web.Models;

public class AdoptionInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Se debe indicar la mascota.")]
    public int PetId { get; set; }

    [Range(1, 10, ErrorMessage = "Los kits de accesorios deben ser entre 1 y 10.")]
    public int AccessoryKitCount { get; set; }

    [Required(ErrorMessage = "El nombre del adoptante es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre del adoptante debe tener entre 3 y 100 caracteres.")]
    public string AdopterName { get; set; } = string.Empty;
}