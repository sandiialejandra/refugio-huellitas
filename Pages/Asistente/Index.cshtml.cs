using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using RefugioMascotas.Web.Services;

namespace RefugioMascotas.Web.Pages.Asistente;

public class IndexModel(BaseConocimiento baseConocimiento, IOptions<OllamaOpciones> ollama, IOptions<IAEnLineaOpciones> enLinea) : PageModel
{
    public IReadOnlyList<InfoDocumento> Documentos { get; private set; } = [];
    public string ModeloLocal => ollama.Value.Modelo;
    public string ModeloEnLinea => $"{enLinea.Value.Proveedor} · {enLinea.Value.Modelo}";

    public string[] Ejemplos { get; } =
    [
        "¿Qué incluye la cuota de adopción?",
        "Si la convivencia no funciona, ¿puedo devolver a la mascota y me reembolsan?",
        "¿Cada cuánto debo desparasitar a mi cachorro?",
        "¿Hay descuento para adoptar un perro senior?",
        "Vivo en un departamento rentado, ¿qué necesito para adoptar?",
        "¿Cuál es la capital de Francia?"
    ];

    public void OnGet() => Documentos = baseConocimiento.Documentos();
}
