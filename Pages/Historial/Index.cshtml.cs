using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RefugioMascotas.Web.Data;
using ConsultaEntidad = RefugioMascotas.Web.Models.ConsultaIA;
using PrediccionEntidad = RefugioMascotas.Web.Models.Prediccion;

namespace RefugioMascotas.Web.Pages.Historial;

/// <summary>Recupera de SQLite las consultas de IA y las predicciones guardadas por la aplicación.</summary>
public class IndexModel(RefugioDB db) : PageModel
{
    public List<ConsultaEntidad> Consultas { get; private set; } = [];
    public List<PrediccionEntidad> Predicciones { get; private set; } = [];
    public int TotalConsultas { get; private set; }
    public int TotalPredicciones { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Tipo { get; set; }

    public async Task OnGetAsync()
    {
        var q = db.ConsultasIA.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Tipo)) q = q.Where(c => c.Tipo == Tipo);

        TotalConsultas = await db.ConsultasIA.CountAsync();
        TotalPredicciones = await db.Predicciones.CountAsync();
        Consultas = await q.OrderByDescending(c => c.Id).Take(50).ToListAsync();
        Predicciones = await db.Predicciones.AsNoTracking().OrderByDescending(p => p.Id).Take(20).ToListAsync();
    }
}
