using System.ComponentModel.DataAnnotations;

namespace RefugioMascotas.Web.Models;

public class PetInput
{
    [Display(Name = "Nombre")]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Raza")]
    [Required(ErrorMessage = "La raza es obligatoria.")]
    [StringLength(100, ErrorMessage = "La raza no puede pasar de 100 caracteres.")]
    public string Breed { get; set; } = string.Empty;

    [Display(Name = "Edad (años)")]
    [Range(0, 30, ErrorMessage = "La edad debe estar entre 0 y 30 años.")]
    public int Age { get; set; }

    [Display(Name = "Tipo")]
    [Required(ErrorMessage = "El tipo es obligatorio.")]
    [RegularExpression("^(Perro|Gato)$", ErrorMessage = "El tipo debe ser Perro o Gato.")]
    public string Type { get; set; } = string.Empty;

    [Display(Name = "Descripción")]
    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(255, ErrorMessage = "La descripción no puede pasar de 255 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Cuota de adopción")]
    [Range(0, 10000, ErrorMessage = "La cuota debe estar entre 0 y 10,000.")]
    public decimal CuotaAdopcion { get; set; }

    [Display(Name = "Costo de atención (interno)")]
    [Range(0, 100000, ErrorMessage = "El costo de atención no puede ser negativo.")]
    public decimal CostoAtencion { get; set; }
}