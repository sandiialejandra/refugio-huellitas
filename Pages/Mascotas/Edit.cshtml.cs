using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Pages.Mascotas;

public class EditModel(IPetRepository repo) : PageModel
{
    [BindProperty]
    public PetInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await repo.FindAsync(id);
        if (p is null) return NotFound();

        Input = new PetInput
        {
            Name = p.Name, Breed = p.Breed, Age = p.Age, Type = p.Type,
            Description = p.Description, CuotaAdopcion = p.CuotaAdopcion,
            CostoAtencion = p.CostoAtencion
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!ModelState.IsValid) return Page();

        var p = await repo.FindAsync(id);
        if (p is null) return NotFound();

        p.Name = Input.Name; p.Breed = Input.Breed; p.Age = Input.Age;
        p.Type = Input.Type; p.Description = Input.Description;
        p.CuotaAdopcion = Input.CuotaAdopcion; p.CostoAtencion = Input.CostoAtencion;

        await repo.UpdateAsync(p);

        return RedirectToPage("Index");
    }
}