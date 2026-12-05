using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Pages.Prediccion;

public class IndexModel(ModeloAdopcion modelo, IPetRepository repo) : PageModel
{
    public MetricasModelo Metricas => modelo.Metricas;
    public List<Pet> Mascotas { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public int? PetId { get; set; }

    public async Task OnGetAsync() => Mascotas = await repo.ListAsync();
}
