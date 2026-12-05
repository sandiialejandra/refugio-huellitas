using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Pages.Mascotas;

public class CreateModel(IPetRepository repo) : PageModel
{
    [BindProperty]
    public PetInput Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if(!ModelState.IsValid) return Page();

        await repo.AddAsync(new Pet
        {
            Name = Input.Name,
            Breed = Input.Breed,
            Age = Input.Age,
            Type = Input.Type,
            Description = Input.Description,
            CuotaAdopcion = Input.CuotaAdopcion,
            CostoAtencion = Input.CostoAtencion,
            Activo = true
        });

        return RedirectToPage("Index");
    }
}