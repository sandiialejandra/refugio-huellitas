using System.Globalization;
using System.Text;

namespace RefugioMascotas.Web.Services;

/// <summary>Un pasaje de un documento: la unidad que se busca y se cita.</summary>
public record Fragmento(
    int Id,
    string Documento,        // nombre del archivo, p. ej. manual_adopcion.md
    string TituloDocumento,
    string Seccion,          // encabezado "##"
    string Subseccion,       // encabezado "###" (o "Párrafo N" si el archivo no tiene encabezados)
    string Texto,
    int LineaInicio,
    int LineaFin)
{
    public string Lineas => LineaInicio == LineaFin ? $"{LineaInicio}" : $"{LineaInicio}-{LineaFin}";
    public string Referencia => $"{Documento} · {Subseccion} (líneas {Lineas})";
}

public record ResultadoBusqueda(Fragmento Fragmento, double Puntaje);

public record InfoDocumento(string Archivo, string Titulo, int Fragmentos, long Bytes);

/// <summary>
/// Base de conocimiento: lee los documentos de la carpeta Documentos (.md y .txt),
/// los divide en fragmentos por sección y los indexa con BM25 para recuperar
/// los pasajes más relevantes a una pregunta.
/// </summary>
public class BaseConocimiento
{
    public static readonly string[] ExtensionesPermitidas = [".md", ".txt"];
    public const long TamanoMaximo = 1024 * 1024; // 1 MB

    static readonly HashSet<string> PalabrasVacias = new(
        ("a al algo ante antes como con contra cual cuales cuando de del desde donde durante e el ella ellas ellos en entre era es esa ese eso " +
         "esta este esto estos estas fue ha hay hasta la las le les lo los mas me mi mis muy no nos o para pero por porque que quien se ser si " +
         "sin sobre son su sus tambien te tiene tu un una uno unos unas y ya yo puedo puede debo debe cuanto cuanta cuantos cuantas hacer tengo")
        .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    const double K1 = 1.2;
    const double B = 0.75;

    sealed class Indice
    {
        public required List<Fragmento> Fragmentos { get; init; }
        public required List<List<string>> Tokens { get; init; }
        public required Dictionary<string, int> FrecuenciaDocumental { get; init; }
        public required double LongitudPromedio { get; init; }
    }

    readonly object _candado = new();
    volatile Indice _indice;

    public string Carpeta { get; }

    public BaseConocimiento(IWebHostEnvironment env)
    {
        Carpeta = Path.Combine(env.ContentRootPath, "Documentos");
        Directory.CreateDirectory(Carpeta);
        _indice = ConstruirIndice();
    }

    public IReadOnlyList<Fragmento> Fragmentos => _indice.Fragmentos;

    public IReadOnlyList<InfoDocumento> Documentos()
        => _indice.Fragmentos
            .GroupBy(f => f.Documento)
            .Select(g => new InfoDocumento(g.Key, g.First().TituloDocumento, g.Count(),
                new FileInfo(Path.Combine(Carpeta, g.Key)).Length))
            .OrderBy(d => d.Archivo)
            .ToList();

    /// <summary>Recupera los fragmentos más relevantes (puntaje BM25 &gt; 0).</summary>
    public List<ResultadoBusqueda> Buscar(string pregunta, int cantidad = 3)
    {
        var indice = _indice;
        var consulta = Tokenizar(pregunta).Distinct().ToList();
        int n = indice.Fragmentos.Count;
        var resultados = new List<ResultadoBusqueda>();

        for (int i = 0; i < n; i++)
        {
            var tokens = indice.Tokens[i];
            double puntaje = 0;
            foreach (var termino in consulta)
            {
                if (!indice.FrecuenciaDocumental.TryGetValue(termino, out var df)) continue;
                int f = tokens.Count(t => t == termino);
                if (f == 0) continue;
                double idf = Math.Log(1 + (n - df + 0.5) / (df + 0.5));
                puntaje += idf * f * (K1 + 1) / (f + K1 * (1 - B + B * tokens.Count / indice.LongitudPromedio));
            }
            if (puntaje > 0) resultados.Add(new ResultadoBusqueda(indice.Fragmentos[i], Math.Round(puntaje, 3)));
        }

        return resultados.OrderByDescending(r => r.Puntaje).Take(cantidad).ToList();
    }

    /// <summary>Elige la oración del fragmento que más palabras comparte con la respuesta y la pregunta.</summary>
    public static string? OracionClave(Fragmento fragmento, string respuesta, string pregunta)
    {
        var referencia = Tokenizar(respuesta + " " + pregunta).ToHashSet();
        var oraciones = fragmento.Texto
            .Split(". ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(o => o.EndsWith('.') ? o : o + ".")
            .ToList();
        if (oraciones.Count == 0) return null;

        return oraciones
            .Select(o => (Oracion: o, Coincidencias: Tokenizar(o).Distinct().Count(referencia.Contains)))
            .OrderByDescending(t => t.Coincidencias)
            .First().Oracion;
    }

    /// <summary>Guarda un documento nuevo en la carpeta y vuelve a indexar.</summary>
    public void AgregarDocumento(string nombreArchivo, string contenido)
    {
        var nombre = Path.GetFileName(nombreArchivo);
        File.WriteAllText(Path.Combine(Carpeta, nombre), contenido, Encoding.UTF8);
        lock (_candado)
        {
            _indice = ConstruirIndice();
        }
    }

    Indice ConstruirIndice()
    {
        var fragmentos = new List<Fragmento>();
        var archivos = Directory.EnumerateFiles(Carpeta)
            .Where(a => ExtensionesPermitidas.Contains(Path.GetExtension(a).ToLowerInvariant()))
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase);

        foreach (var archivo in archivos)
            fragmentos.AddRange(Fragmentar(Path.GetFileName(archivo), File.ReadAllLines(archivo), fragmentos.Count + 1));

        // El título de la subsección se cuenta dos veces para darle más peso
        var tokens = fragmentos.Select(f => Tokenizar($"{f.Subseccion} {f.Subseccion} {f.Texto}")).ToList();
        var df = new Dictionary<string, int>();
        foreach (var lista in tokens)
            foreach (var t in lista.Distinct())
                df[t] = df.TryGetValue(t, out var c) ? c + 1 : 1;

        return new Indice
        {
            Fragmentos = fragmentos,
            Tokens = tokens,
            FrecuenciaDocumental = df,
            LongitudPromedio = tokens.Count == 0 ? 1 : Math.Max(1, tokens.Average(t => t.Count))
        };
    }

    /// <summary>
    /// Divide un archivo en fragmentos: uno por cada encabezado "##" o "###".
    /// Si no hay encabezados, cada párrafo (separado por línea en blanco) es un fragmento.
    /// </summary>
    static List<Fragmento> Fragmentar(string archivo, string[] lineas, int primerId)
    {
        var resultado = new List<Fragmento>();
        string titulo = Path.GetFileNameWithoutExtension(archivo);
        string seccion = "";
        string? encabezado = null;
        var cuerpo = new List<string>();
        int inicio = 0;
        int parrafo = 0;

        void Cerrar(int fin)
        {
            if (cuerpo.Count > 0)
            {
                var nombre = encabezado ?? $"Párrafo {++parrafo}";
                resultado.Add(new Fragmento(primerId + resultado.Count, archivo, titulo,
                    seccion == "" ? nombre : seccion, nombre, string.Join(" ", cuerpo), inicio, fin));
            }
            cuerpo.Clear();
        }

        for (int i = 0; i < lineas.Length; i++)
        {
            int numero = i + 1;
            var l = lineas[i].Trim();

            if (l.StartsWith("# "))
            {
                Cerrar(numero - 1);
                titulo = l[2..].Trim();
                encabezado = null;
            }
            else if (l.StartsWith("## "))
            {
                Cerrar(numero - 1);
                seccion = l[3..].Trim();
                encabezado = seccion;
            }
            else if (l.StartsWith("### "))
            {
                Cerrar(numero - 1);
                encabezado = l[4..].Trim();
            }
            else if (l.Length == 0)
            {
                // Sin encabezado, la línea en blanco separa párrafos
                if (encabezado is null) Cerrar(numero - 1);
            }
            else
            {
                if (cuerpo.Count == 0) inicio = numero;
                cuerpo.Add(l);
            }
        }
        Cerrar(lineas.Length);
        return resultado;
    }

    /// <summary>
    /// Normaliza el texto: minúsculas, sin acentos, sin palabras vacías y con
    /// truncado a 5 letras (stemming sencillo para español: "rentado" y "rentada" → "renta").
    /// </summary>
    public static List<string> Tokenizar(string texto)
    {
        var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var ch in descompuesto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (categoria == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        }

        var tokens = new List<string>();
        foreach (var palabra in sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (palabra.Length < 2 || PalabrasVacias.Contains(palabra)) continue;
            string raiz = palabra.Length > 5 ? palabra[..5]
                        : palabra.Length > 3 && palabra.EndsWith('s') ? palabra[..^1]
                        : palabra;
            tokens.Add(raiz);
        }
        return tokens;
    }
}
