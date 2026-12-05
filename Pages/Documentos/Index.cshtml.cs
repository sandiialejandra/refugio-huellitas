using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Pages.Documentos;

public class IndexModel(BaseConocimiento baseConocimiento) : PageModel
{
    public IReadOnlyList<InfoDocumento> Documentos { get; private set; } = [];
    public List<Fragmento> Fragmentos { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Doc { get; set; }

    [BindProperty]
    public IFormFile? Archivo { get; set; }

    [TempData]
    public string? Mensaje { get; set; }

    public void OnGet() => Cargar();

    public IActionResult OnPostSubir()
    {
        if (Archivo is null || Archivo.Length == 0)
            ModelState.AddModelError(nameof(Archivo), "Selecciona un archivo con contenido.");
        else
        {
            var extension = Path.GetExtension(Archivo.FileName).ToLowerInvariant();
            if (!BaseConocimiento.ExtensionesPermitidas.Contains(extension))
                ModelState.AddModelError(nameof(Archivo), "Solo se aceptan archivos .md o .txt.");
            else if (Archivo.Length > BaseConocimiento.TamanoMaximo)
                ModelState.AddModelError(nameof(Archivo), "El archivo no puede pesar más de 1 MB.");
        }

        if (!ModelState.IsValid)
        {
            Cargar();
            return Page();
        }

        string contenido;
        using (var lector = new StreamReader(Archivo!.OpenReadStream(), Encoding.UTF8))
            contenido = lector.ReadToEnd();

        if (string.IsNullOrWhiteSpace(contenido))
        {
            ModelState.AddModelError(nameof(Archivo), "El archivo está vacío.");
            Cargar();
            return Page();
        }

        var nombre = Path.GetFileName(Archivo.FileName);
        baseConocimiento.AgregarDocumento(nombre, contenido);
        Mensaje = $"Se agregó \"{nombre}\" y se volvió a indexar la base de conocimiento.";
        return RedirectToPage(new { doc = nombre });
    }

    void Cargar()
    {
        Documentos = baseConocimiento.Documentos();
        Doc ??= Documentos.FirstOrDefault()?.Archivo;
        Fragmentos = baseConocimiento.Fragmentos.Where(f => f.Documento == Doc).ToList();
    }
}
