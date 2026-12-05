using System.Globalization;

namespace RefugioMascotas.Web.Services;

/// <summary>Un registro del historial de adopciones (Datos/historial_adopciones.csv).</summary>
public record RegistroAdopcion(
    int Id,
    string Tipo,
    int Edad,
    string Tamano,
    bool Esterilizado,
    bool NecesidadesEspeciales,
    double Cuota,
    DateOnly FechaIngreso,
    DateOnly FechaAdopcion,
    int DiasEnRefugio,
    bool Adoptado30Dias);

/// <summary>
/// Carga el historial de adopciones desde el CSV una sola vez (singleton).
/// Es la fuente de datos de las gráficas y del entrenamiento del modelo.
/// </summary>
public class HistorialAdopciones
{
    public string Ruta { get; }
    public IReadOnlyList<RegistroAdopcion> Registros { get; }

    public HistorialAdopciones(IWebHostEnvironment env)
    {
        Ruta = Path.Combine(env.ContentRootPath, "Datos", "historial_adopciones.csv");
        Registros = Cargar(Ruta);
    }

    public static List<RegistroAdopcion> Cargar(string ruta)
    {
        if (!File.Exists(ruta))
            throw new FileNotFoundException($"No se encontró el archivo de datos: {ruta}");

        var ci = CultureInfo.InvariantCulture;
        var lista = new List<RegistroAdopcion>();

        foreach (var linea in File.ReadLines(ruta).Skip(1))   // la primera línea es el encabezado
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            var c = linea.Split(',');
            if (c.Length < 11) continue;

            lista.Add(new RegistroAdopcion(
                Id: int.Parse(c[0], ci),
                Tipo: c[1].Trim(),
                Edad: int.Parse(c[2], ci),
                Tamano: c[3].Trim(),
                Esterilizado: c[4].Trim() == "1",
                NecesidadesEspeciales: c[5].Trim() == "1",
                Cuota: double.Parse(c[6], ci),
                FechaIngreso: DateOnly.ParseExact(c[7].Trim(), "yyyy-MM-dd", ci),
                FechaAdopcion: DateOnly.ParseExact(c[8].Trim(), "yyyy-MM-dd", ci),
                DiasEnRefugio: int.Parse(c[9], ci),
                Adoptado30Dias: c[10].Trim() == "1"));
        }
        return lista;
    }
}
