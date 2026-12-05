using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace RefugioMascotas.Web.Services;

/// <summary>Contrato común para los dos modelos de lenguaje (local y en línea).</summary>
public interface IModeloLenguaje
{
    /// <summary>Nombre visible, p. ej. "Ollama · qwen2.5:3b".</summary>
    string Nombre { get; }

    Task<string> CompletarAsync(string instrucciones, string mensaje, CancellationToken ct = default);
}

/// <summary>Error controlado al consultar un modelo; el mensaje se muestra al usuario.</summary>
public class ServicioIAException(string mensaje, Exception? interna = null) : Exception(mensaje, interna);

public class OllamaOpciones
{
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Modelo { get; set; } = "qwen2.5:3b";
    public int TimeoutSegundos { get; set; } = 180;
}

public class IAEnLineaOpciones
{
    public string Proveedor { get; set; } = "Groq";
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string Modelo { get; set; } = "openai/gpt-oss-20b";
    public string ApiKey { get; set; } = "";
    public int MaxTokens { get; set; } = 1500;
    public int TimeoutSegundos { get; set; } = 60;
}

/// <summary>
/// Modelo de lenguaje LOCAL: Qwen ejecutándose en Ollama (POST /api/chat).
/// </summary>
public class ModeloLocalOllama(HttpClient http, IOptions<OllamaOpciones> opciones) : IModeloLenguaje
{
    readonly OllamaOpciones _op = opciones.Value;

    public string Nombre => $"Ollama · {_op.Modelo} (local)";

    public async Task<string> CompletarAsync(string instrucciones, string mensaje, CancellationToken ct = default)
    {
        var cuerpo = new
        {
            model = _op.Modelo,
            stream = false,
            options = new { temperature = 0.2 },
            messages = new object[]
            {
                new { role = "system", content = instrucciones },
                new { role = "user", content = mensaje }
            }
        };

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await http.PostAsJsonAsync($"{_op.BaseUrl.TrimEnd('/')}/api/chat", cuerpo, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new ServicioIAException(
                $"No se pudo conectar con Ollama en {_op.BaseUrl}. Verifica que Ollama esté abierto (ollama serve).", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new ServicioIAException(
                $"Ollama tardó más de {_op.TimeoutSegundos} s en responder. La primera consulta carga el modelo en memoria; intenta de nuevo.", ex);
        }

        var texto = await respuesta.Content.ReadAsStringAsync(ct);
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
            throw new ServicioIAException($"El modelo '{_op.Modelo}' no está descargado. Ejecuta: ollama pull {_op.Modelo}");
        if (!respuesta.IsSuccessStatusCode)
            throw new ServicioIAException($"Ollama respondió {(int)respuesta.StatusCode}: {Recortar(texto)}");

        try
        {
            using var json = JsonDocument.Parse(texto);
            var contenido = json.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "";
            return LimpiarRazonamiento(contenido);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new ServicioIAException("La respuesta de Ollama no tiene el formato esperado.", ex);
        }
    }

    /// <summary>Los modelos Qwen3 pueden incluir su razonamiento entre etiquetas think; se quita.</summary>
    internal static string LimpiarRazonamiento(string texto)
        => Regex.Replace(texto, "<think>[\\s\\S]*?</think>", "").Trim();

    internal static string Recortar(string texto) => texto.Length > 300 ? texto[..300] + "…" : texto;
}

/// <summary>
/// Servicio de IA EN LÍNEA compatible con la API de OpenAI (POST /chat/completions).
/// Funciona con Groq (api.groq.com/openai/v1), Hugging Face (router.huggingface.co/v1) u OpenAI (api.openai.com/v1)
/// cambiando BaseUrl, Modelo y ApiKey en la configuración.
/// </summary>
public class ModeloEnLinea(HttpClient http, IOptions<IAEnLineaOpciones> opciones) : IModeloLenguaje
{
    readonly IAEnLineaOpciones _op = opciones.Value;

    public string Nombre => $"{_op.Proveedor} · {_op.Modelo} (en línea)";

    public async Task<string> CompletarAsync(string instrucciones, string mensaje, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_op.ApiKey))
            throw new ServicioIAException(
                "Falta la clave del servicio en línea. Configúrala con: dotnet user-secrets set \"IAEnLinea:ApiKey\" \"tu_token\"");

        var cuerpo = new
        {
            model = _op.Modelo,
            temperature = 0.7,
            max_tokens = _op.MaxTokens,
            messages = new object[]
            {
                new { role = "system", content = instrucciones },
                new { role = "user", content = mensaje }
            }
        };

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, $"{_op.BaseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = JsonContent.Create(cuerpo)
        };
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _op.ApiKey);

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await http.SendAsync(solicitud, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new ServicioIAException($"No se pudo conectar con {_op.Proveedor}. Revisa tu conexión a internet.", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new ServicioIAException($"{_op.Proveedor} tardó más de {_op.TimeoutSegundos} s en responder.", ex);
        }

        var texto = await respuesta.Content.ReadAsStringAsync(ct);
        if (respuesta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new ServicioIAException($"{_op.Proveedor} rechazó la clave de acceso (código {(int)respuesta.StatusCode}). Revisa el token configurado.");
        if (!respuesta.IsSuccessStatusCode)
            throw new ServicioIAException($"{_op.Proveedor} respondió {(int)respuesta.StatusCode}: {ModeloLocalOllama.Recortar(texto)}");

        try
        {
            using var json = JsonDocument.Parse(texto);
            var contenido = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            contenido = ModeloLocalOllama.LimpiarRazonamiento(contenido);
            if (contenido.Length == 0)
                throw new ServicioIAException($"{_op.Proveedor} no devolvió texto. Aumenta IAEnLinea:MaxTokens o prueba otro modelo.");
            return contenido;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new ServicioIAException($"La respuesta de {_op.Proveedor} no tiene el formato esperado.", ex);
        }
    }
}
