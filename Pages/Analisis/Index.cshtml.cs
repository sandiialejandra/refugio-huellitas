using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Pages.Analisis;

public class IndexModel(AnalisisService analisis) : PageModel
{
    public ResumenAnalisis Resumen { get; private set; } = null!;

    public void OnGet() => Resumen = analisis.ObtenerResumen();
}
