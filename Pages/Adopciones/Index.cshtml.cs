using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Pages.Adopciones;

public class IndexModel(RefugioDB db) : PageModel
{
    public List<Adoption> Adopciones { get; private set; } = [];
    public decimal Total => Adopciones.Sum(a => a.Total);

    public async Task OnGetAsync()
        => Adopciones = await db.Adoptions.AsNoTracking()
            .Include(a => a.Pet)
            .OrderByDescending(a => a.Fecha)
            .ToListAsync();
} 