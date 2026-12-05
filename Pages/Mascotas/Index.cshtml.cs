using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Pages.Mascotas;

public class IndexModel(IPetRepository repo) : PageModel
{
    public List<Pet> Pets { get; private set; } = []; 

    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    public async Task OnGetAsync()
        => Pets = await repo.ListAsync(Busqueda); 
}