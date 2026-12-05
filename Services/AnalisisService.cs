using System.Globalization;

namespace RefugioMascotas.Web.Services;

public record SerieGrafica(string Nombre, IReadOnlyList<double> Valores);

public record DatosGrafica(IReadOnlyList<string> Etiquetas, IReadOnlyList<SerieGrafica> Series);

public record ResumenAnalisis(
    int TotalRegistros,
    double PromedioDias,
    double MedianaDias,
    double PorcentajeAdoptado30,
    DatosGrafica DiasPorEdad,        // gráfica 1: barras agrupadas (perro / gato)
    DatosGrafica RapidezPorTalla,    // gráfica 2: % adoptado en 30 días o menos
    DatosGrafica IngresosVsAdopciones, // gráfica 3: líneas por mes
    IReadOnlyList<string> Hallazgos,
    string Implicacion);

/// <summary>
/// Calcula los indicadores y las series para las gráficas a partir del historial,
/// y redacta la interpretación del patrón con valores concretos.
/// </summary>
public class AnalisisService(HistorialAdopciones historial)
{
    public static readonly string[] GruposEdad = ["Cachorro (0-1)", "Joven (2-3)", "Adulto (4-7)", "Senior (8+)"];
    public static readonly string[] Tallas = ["Chico", "Mediano", "Grande"];

    public static int GrupoEdad(int edad) => edad <= 1 ? 0 : edad <= 3 ? 1 : edad <= 7 ? 2 : 3;

    public ResumenAnalisis ObtenerResumen()
    {
        var r = historial.Registros;

        // --- Gráfica 1: días promedio en el refugio por grupo de edad y tipo
        double[] DiasPorGrupo(string tipo) => GruposEdad
            .Select((_, g) => Promedio(r.Where(x => x.Tipo == tipo && GrupoEdad(x.Edad) == g).Select(x => (double)x.DiasEnRefugio)))
            .ToArray();

        var diasPorEdad = new DatosGrafica(GruposEdad,
        [
            new SerieGrafica("Perros", DiasPorGrupo("Perro")),
            new SerieGrafica("Gatos", DiasPorGrupo("Gato"))
        ]);

        // --- Gráfica 2: % adoptado en 30 días o menos por talla
        var pctTalla = Tallas
            .Select(t => Porcentaje(r.Where(x => x.Tamano == t)))
            .ToArray();
        var rapidezPorTalla = new DatosGrafica(Tallas, [new SerieGrafica("% adoptado en 30 días o menos", pctTalla)]);

        // --- Gráfica 3: ingresos vs adopciones por mes
        var meses = r.Select(x => Mes(x.FechaIngreso))
            .Concat(r.Select(x => Mes(x.FechaAdopcion)))
            .Distinct().OrderBy(m => m).ToList();
        var ingresos = meses.Select(m => (double)r.Count(x => Mes(x.FechaIngreso) == m)).ToArray();
        var adopciones = meses.Select(m => (double)r.Count(x => Mes(x.FechaAdopcion) == m)).ToArray();
        var ingresosVsAdopciones = new DatosGrafica(meses,
        [
            new SerieGrafica("Ingresos", ingresos),
            new SerieGrafica("Adopciones", adopciones)
        ]);

        // --- Interpretación con valores concretos
        var hallazgos = new List<string>();

        var cachorros = Promedio(r.Where(x => GrupoEdad(x.Edad) == 0).Select(x => (double)x.DiasEnRefugio));
        var seniors = Promedio(r.Where(x => GrupoEdad(x.Edad) == 3).Select(x => (double)x.DiasEnRefugio));
        if (cachorros > 0)
            hallazgos.Add($"La edad es el factor más fuerte: las mascotas senior (8 años o más) pasan en promedio {seniors:F0} días en el refugio, " +
                          $"{seniors / cachorros:F1} veces más que los cachorros ({cachorros:F0} días).");

        hallazgos.Add($"La talla también influye: se adopta en 30 días o menos el {pctTalla[0]:F0} % de las mascotas chicas, " +
                      $"el {pctTalla[1]:F0} % de las medianas y solo el {pctTalla[2]:F0} % de las grandes.");

        var conNecesidades = Promedio(r.Where(x => x.NecesidadesEspeciales).Select(x => (double)x.DiasEnRefugio));
        var sinNecesidades = Promedio(r.Where(x => !x.NecesidadesEspeciales).Select(x => (double)x.DiasEnRefugio));
        hallazgos.Add($"Las mascotas con necesidades especiales tardan en promedio {conNecesidades:F0} días contra {sinNecesidades:F0} días del resto.");

        var invierno = Promedio(r.Where(x => x.FechaIngreso.Month is 12 or 1).Select(x => (double)x.DiasEnRefugio));
        var verano = Promedio(r.Where(x => x.FechaIngreso.Month is 6 or 7 or 8).Select(x => (double)x.DiasEnRefugio));
        hallazgos.Add($"Hay estacionalidad: quienes ingresan en diciembre o enero se adoptan en {invierno:F0} días en promedio, " +
                      $"y quienes ingresan de junio a agosto en {verano:F0} días.");

        var implicacion =
            "Para el refugio esto significa que los perros y gatos senior, de talla grande o con necesidades especiales " +
            "son los que más tiempo ocupan un lugar y generan más costo de atención. Conviene detectarlos al ingresar " +
            "(con el modelo de predicción) y darles prioridad en publicaciones y campañas, sobre todo antes del verano.";

        var dias = r.Select(x => (double)x.DiasEnRefugio).OrderBy(d => d).ToList();

        return new ResumenAnalisis(
            TotalRegistros: r.Count,
            PromedioDias: Math.Round(Promedio(dias), 1),
            MedianaDias: dias.Count == 0 ? 0 : dias[dias.Count / 2],
            PorcentajeAdoptado30: Math.Round(Porcentaje(r), 1),
            DiasPorEdad: diasPorEdad,
            RapidezPorTalla: rapidezPorTalla,
            IngresosVsAdopciones: ingresosVsAdopciones,
            Hallazgos: hallazgos,
            Implicacion: implicacion);
    }

    static string Mes(DateOnly d) => d.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    static double Promedio(IEnumerable<double> valores)
    {
        var lista = valores.ToList();
        return lista.Count == 0 ? 0 : Math.Round(lista.Average(), 1);
    }

    static double Porcentaje(IEnumerable<RegistroAdopcion> registros)
    {
        var lista = registros.ToList();
        return lista.Count == 0 ? 0 : Math.Round(100.0 * lista.Count(x => x.Adoptado30Dias) / lista.Count, 1);
    }
}
