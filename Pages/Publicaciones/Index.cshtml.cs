using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Pages.Publicaciones;

public class IndexModel(IPetRepository repo, RefugioDB db, IOptions<OllamaOpciones> ollama, IOptions<IAEnLineaOpciones> enLinea) : PageModel
{
    public List<Pet> Mascotas { get; private set; } = [];
    public List<ConsultaIA> Anteriores { get; private set; } = [];
    public string ModeloLocal => ollama.Value.Modelo;
    public string ModeloEnLinea => $"{enLinea.Value.Proveedor} · {enLinea.Value.Modelo}";

    [BindProperty(SupportsGet = true)]
    public int? PetId { get; set; }

    public async Task OnGetAsync()
    {
        Mascotas = await repo.ListAsync();
        Anteriores = await db.ConsultasIA.AsNoTracking()
            .Where(c => c.Tipo == "Publicación" && c.Exitosa)
            .OrderByDescending(c => c.Id)
            .Take(5)
            .ToListAsync();
    }
}
