using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Services;

/// <summary>Resultado de una operación de IA: datos si salió bien, o el error y la evidencia recuperada.</summary>
public record ResultadoIA<T>(T? Datos, string? Error, string Modelo, IReadOnlyList<FuenteDto> Fuentes) where T : class;

/// <summary>
/// Orquesta las dos tareas de IA generativa y las guarda en la base de datos:
/// 1) Responder preguntas con base en los documentos del refugio (por defecto con el modelo LOCAL).
/// 2) Redactar la publicación de adopción de una mascota (por defecto con el servicio EN LÍNEA).
/// </summary>
public class AsistenteIA(
    RefugioDB db,
    BaseConocimiento baseConocimiento,
    ModeloLocalOllama modeloLocal,
    ModeloEnLinea modeloEnLinea)
{
    public const string SinRespuesta = "No encontré esa información en los documentos del refugio.";

    IModeloLenguaje Elegir(string? modelo) => modelo == "enlinea" ? modeloEnLinea : modeloLocal;

    // ------------------------------------------------------------------
    // 1) Preguntas sobre los documentos (recuperación + generación)
    // ------------------------------------------------------------------
    public async Task<ResultadoIA<PreguntaRespuestaDto>> PreguntarAsync(PreguntaInput input, CancellationToken ct = default)
    {
        var pregunta = input.Pregunta!.Trim();
        var modelo = Elegir(input.Modelo);
        var reloj = Stopwatch.StartNew();

        // Paso 1: recuperar los pasajes más relevantes
        var recuperados = baseConocimiento.Buscar(pregunta, 3);

        if (recuperados.Count == 0)
        {
            var consultaVacia = await GuardarAsync("Documentos", pregunta, SinRespuesta, null, "Sin consulta al modelo", reloj, true, null, ct);
            return new ResultadoIA<PreguntaRespuestaDto>(
                new PreguntaRespuestaDto(consultaVacia.Id, pregunta, SinRespuesta, false, "Sin consulta al modelo", consultaVacia.DuracionMs, []),
                null, "Sin consulta al modelo", []);
        }

        // Paso 2: armar el contexto con etiquetas F1, F2, F3
        var contexto = new StringBuilder();
        for (int i = 0; i < recuperados.Count; i++)
        {
            var f = recuperados[i].Fragmento;
            contexto.AppendLine($"[F{i + 1}] ({f.TituloDocumento} — {f.Subseccion}): {f.Texto}");
        }

        var instrucciones =
            "Eres el asistente del Refugio Huellitas. Responde en español, de forma clara y en máximo 4 oraciones, " +
            "usando ÚNICAMENTE la información de los fragmentos proporcionados. Después de cada dato escribe entre corchetes " +
            "la etiqueta del fragmento que lo respalda, por ejemplo [F1]. No inventes datos. " +
            $"Si los fragmentos no contienen la respuesta, responde exactamente: \"{SinRespuesta}\"";

        var mensaje = $"Fragmentos:\n{contexto}\nPregunta: {pregunta}";

        // Paso 3: consultar al modelo de lenguaje
        string respuesta;
        try
        {
            respuesta = await modelo.CompletarAsync(instrucciones, mensaje, ct);
        }
        catch (ServicioIAException ex)
        {
            var fuentesSinModelo = ConstruirFuentes(recuperados, "", pregunta, []);
            await GuardarAsync("Documentos", pregunta, $"ERROR: {ex.Message}", ResumenFuentes(fuentesSinModelo), modelo.Nombre, reloj, false, null, ct);
            return new ResultadoIA<PreguntaRespuestaDto>(null, ex.Message, modelo.Nombre, fuentesSinModelo);
        }

        // Paso 4: identificar qué fragmentos citó el modelo
        var citados = Regex.Matches(respuesta, @"\[F(\d+)\]")
            .Select(m => int.Parse(m.Groups[1].Value))
            .ToHashSet();
        bool encontrado = !respuesta.Contains(SinRespuesta, StringComparison.OrdinalIgnoreCase);
        var fuentes = ConstruirFuentes(recuperados, respuesta, pregunta, citados);

        var consulta = await GuardarAsync("Documentos", pregunta, respuesta, ResumenFuentes(fuentes.Where(f => f.Citado)), modelo.Nombre, reloj, true, null, ct);

        return new ResultadoIA<PreguntaRespuestaDto>(
            new PreguntaRespuestaDto(consulta.Id, pregunta, respuesta, encontrado, modelo.Nombre, consulta.DuracionMs, fuentes),
            null, modelo.Nombre, fuentes);
    }

    static List<FuenteDto> ConstruirFuentes(List<ResultadoBusqueda> recuperados, string respuesta, string pregunta, HashSet<int> citados)
        => recuperados.Select((r, i) => new FuenteDto(
                Etiqueta: $"F{i + 1}",
                FragmentoId: r.Fragmento.Id,
                Documento: r.Fragmento.Documento,
                TituloDocumento: r.Fragmento.TituloDocumento,
                Seccion: r.Fragmento.Seccion,
                Subseccion: r.Fragmento.Subseccion,
                Lineas: r.Fragmento.Lineas,
                Texto: r.Fragmento.Texto,
                OracionClave: BaseConocimiento.OracionClave(r.Fragmento, respuesta, pregunta),
                Puntaje: r.Puntaje,
                Citado: citados.Contains(i + 1)))
            .ToList();

    static string ResumenFuentes(IEnumerable<FuenteDto> fuentes)
        => string.Join(" | ", fuentes.Select(f => $"[{f.Etiqueta}] {f.Documento} · {f.Subseccion} (líneas {f.Lineas})"));

    // ------------------------------------------------------------------
    // 2) Publicación de adopción para redes sociales
    // ------------------------------------------------------------------
    public async Task<ResultadoIA<PublicacionDto>> GenerarPublicacionAsync(Pet pet, PublicacionInput input, CancellationToken ct = default)
    {
        var modelo = Elegir(input.Modelo ?? "enlinea");
        var tono = string.IsNullOrWhiteSpace(input.Tono) ? "Tierno" : input.Tono;
        var reloj = Stopwatch.StartNew();

        var instrucciones =
            "Eres responsable de redes sociales del Refugio Huellitas. Escribe en español una publicación para Facebook e Instagram " +
            "de 60 a 90 palabras que invite a adoptar a la mascota. Usa 2 o 3 emojis y termina con 3 hashtags. " +
            "Menciona su nombre. No inventes enfermedades, edades ni rasgos que no estén en la ficha. " +
            "Cierra invitando a enviar la solicitud desde la app del refugio. Devuelve solo el texto de la publicación.";

        var ficha =
            $"Ficha de la mascota:\n- Nombre: {pet.Name}\n- Tipo: {pet.Type}\n- Raza: {pet.Breed}\n- Edad: {pet.Age} años\n" +
            $"- Descripción del refugio: {pet.Description}\n- Cuota de adopción: ${pet.CuotaAdopcion:F0} MXN (incluye esterilización, vacunas y microchip)\n" +
            $"Tono deseado: {tono}.";

        string texto;
        try
        {
            texto = await modelo.CompletarAsync(instrucciones, ficha, ct);
        }
        catch (ServicioIAException ex)
        {
            await GuardarAsync("Publicación", $"{pet.Name} ({tono})", $"ERROR: {ex.Message}", null, modelo.Nombre, reloj, false, pet.Id, ct);
            return new ResultadoIA<PublicacionDto>(null, ex.Message, modelo.Nombre, []);
        }

        // Comprobación automática de la calidad del texto generado
        int palabras = texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        bool mencionaNombre = texto.Contains(pet.Name, StringComparison.OrdinalIgnoreCase);
        bool longitudAdecuada = palabras is >= 40 and <= 130;

        var consulta = await GuardarAsync("Publicación", $"{pet.Name} ({tono})", texto, null, modelo.Nombre, reloj, true, pet.Id, ct);

        return new ResultadoIA<PublicacionDto>(
            new PublicacionDto(consulta.Id, pet.Id, pet.Name, texto, modelo.Nombre, consulta.DuracionMs, palabras, mencionaNombre, longitudAdecuada),
            null, modelo.Nombre, []);
    }

    async Task<ConsultaIA> GuardarAsync(string tipo, string entrada, string respuesta, string? fuentes, string modelo,
        Stopwatch reloj, bool exitosa, int? petId, CancellationToken ct)
    {
        var consulta = new ConsultaIA
        {
            Tipo = tipo,
            Entrada = entrada.Length > 500 ? entrada[..500] : entrada,
            Respuesta = respuesta,
            Fuentes = fuentes,
            Modelo = modelo,
            DuracionMs = (int)reloj.ElapsedMilliseconds,
            Exitosa = exitosa,
            PetId = petId
        };
        db.ConsultasIA.Add(consulta);
        await db.SaveChangesAsync(ct);
        return consulta;
    }
}
