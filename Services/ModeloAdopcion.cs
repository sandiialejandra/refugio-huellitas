using RefugioMascotas.Web.Models;

namespace RefugioMascotas.Web.Services;

public record MatrizConfusion(int VerdaderosPositivos, int FalsosPositivos, int VerdaderosNegativos, int FalsosNegativos);

public record PesoVariable(string Variable, double Peso);

public record MetricasModelo(
    string Algoritmo,
    int RegistrosEntrenamiento,
    int RegistrosPrueba,
    double Exactitud,
    double Precision,
    double Sensibilidad,
    double F1,
    double LineaBase,          // exactitud de predecir siempre la clase más frecuente
    MatrizConfusion Matriz,
    IReadOnlyList<PesoVariable> Pesos);

public record FactorPrediccion(string Variable, string Valor, double Contribucion, string Efecto);

public record CasoSimilar(int Id, string Tipo, int Edad, string Tamano, bool NecesidadesEspeciales, int DiasEnRefugio, bool Adoptado30Dias);

public record ResultadoPrediccion(
    int PrediccionId,
    string? Nombre,
    double Probabilidad,                 // probabilidad de adopción en 30 días o menos (0 a 1)
    string Clase,
    bool AdopcionRapida,
    string Confianza,
    IReadOnlyList<FactorPrediccion> Factores,
    IReadOnlyList<CasoSimilar> CasosSimilares,
    double CoincidenciaConSimilares,     // % de casos similares cuyo resultado real coincide con la predicción
    double DiasPromedioSimilares,
    string Recomendacion,
    MetricasModelo Metricas);

/// <summary>
/// Modelo de aprendizaje automático: regresión logística entrenada con descenso de gradiente
/// sobre el historial de adopciones. Predice si una mascota se adoptará en 30 días o menos.
/// Se entrena una vez al iniciar la aplicación (80 % entrenamiento, 20 % prueba).
/// </summary>
public class ModeloAdopcion
{
    static readonly string[] Variables =
        ["Es perro", "Edad (años)", "Talla mediana", "Talla grande", "Esterilizado", "Necesidades especiales", "Cuota de adopción"];

    const int Iteraciones = 2000;
    const double TasaAprendizaje = 0.1;
    const double Regularizacion = 0.01;
    const int Vecinos = 5;

    readonly double[] _media;
    readonly double[] _desviacion;
    readonly double[] _pesos;
    double _sesgo;
    readonly List<(double[] Z, RegistroAdopcion Registro)> _entrenamiento = [];

    public MetricasModelo Metricas { get; }

    public ModeloAdopcion(HistorialAdopciones historial)
    {
        var registros = historial.Registros;
        int k = Variables.Length;

        // 1) Barajado reproducible (semilla fija) y separación 80/20
        var indices = Enumerable.Range(0, registros.Count).ToArray();
        long estado = 42;
        for (int i = indices.Length - 1; i > 0; i--)
        {
            estado = (estado * 1103515245 + 12345) % 2147483648;
            int j = (int)(estado % (i + 1));
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }
        int nEntrenamiento = (int)(indices.Length * 0.8);
        var idxEntrenamiento = indices.Take(nEntrenamiento).ToArray();
        var idxPrueba = indices.Skip(nEntrenamiento).ToArray();

        var x = registros.Select(r => Vectorizar(r)).ToArray();
        var y = registros.Select(r => r.Adoptado30Dias ? 1.0 : 0.0).ToArray();

        // 2) Estandarización con media y desviación del conjunto de entrenamiento
        _media = new double[k];
        _desviacion = new double[k];
        for (int j = 0; j < k; j++)
        {
            _media[j] = idxEntrenamiento.Average(i => x[i][j]);
            double varianza = idxEntrenamiento.Average(i => Math.Pow(x[i][j] - _media[j], 2));
            _desviacion[j] = varianza > 0 ? Math.Sqrt(varianza) : 1;
        }
        var z = x.Select(v => Estandarizar(v)).ToArray();

        // 3) Entrenamiento: descenso de gradiente por lotes con regularización L2
        _pesos = new double[k];
        _sesgo = 0;
        for (int it = 0; it < Iteraciones; it++)
        {
            var gradiente = new double[k];
            double gradienteSesgo = 0;
            foreach (var i in idxEntrenamiento)
            {
                double error = Sigmoide(_sesgo + Producto(_pesos, z[i])) - y[i];
                for (int j = 0; j < k; j++) gradiente[j] += error * z[i][j];
                gradienteSesgo += error;
            }
            for (int j = 0; j < k; j++)
                _pesos[j] -= TasaAprendizaje * (gradiente[j] / idxEntrenamiento.Length + Regularizacion * _pesos[j]);
            _sesgo -= TasaAprendizaje * gradienteSesgo / idxEntrenamiento.Length;
        }

        foreach (var i in idxEntrenamiento) _entrenamiento.Add((z[i], registros[i]));

        // 4) Evaluación con datos que el modelo no vio (conjunto de prueba)
        int vp = 0, fp = 0, vn = 0, fn = 0;
        foreach (var i in idxPrueba)
        {
            bool predicho = Sigmoide(_sesgo + Producto(_pesos, z[i])) >= 0.5;
            bool real = y[i] == 1.0;
            if (predicho && real) vp++;
            else if (predicho) fp++;
            else if (real) fn++;
            else vn++;
        }
        int positivos = idxPrueba.Count(i => y[i] == 1.0);
        double exactitud = Division(vp + vn, idxPrueba.Length);
        double precision = Division(vp, vp + fp);
        double sensibilidad = Division(vp, vp + fn);
        double f1 = precision + sensibilidad == 0 ? 0 : 2 * precision * sensibilidad / (precision + sensibilidad);

        Metricas = new MetricasModelo(
            Algoritmo: "Regresión logística (descenso de gradiente, L2)",
            RegistrosEntrenamiento: idxEntrenamiento.Length,
            RegistrosPrueba: idxPrueba.Length,
            Exactitud: Math.Round(exactitud, 3),
            Precision: Math.Round(precision, 3),
            Sensibilidad: Math.Round(sensibilidad, 3),
            F1: Math.Round(f1, 3),
            LineaBase: Math.Round(Division(Math.Max(positivos, idxPrueba.Length - positivos), idxPrueba.Length), 3),
            Matriz: new MatrizConfusion(vp, fp, vn, fn),
            Pesos: Variables.Select((v, j) => new PesoVariable(v, Math.Round(_pesos[j], 3))).ToList());
    }

    /// <summary>Aplica el modelo a una mascota nueva (datos ya validados).</summary>
    public ResultadoPrediccion Predecir(PrediccionInput input, int prediccionId = 0)
    {
        var tipo = input.Tipo!;
        var edad = input.Edad!.Value;
        var tamano = input.Tamano!;
        var cuota = (double)input.Cuota!.Value;

        var x = Vectorizar(tipo, edad, tamano, input.Esterilizado, input.NecesidadesEspeciales, cuota);
        var z = Estandarizar(x);
        double probabilidad = Sigmoide(_sesgo + Producto(_pesos, z));
        bool rapida = probabilidad >= 0.5;

        // Explicación: contribución de cada variable (peso × valor estandarizado)
        string[] valores =
        [
            tipo, $"{edad} años", tamano == "Mediano" ? "Sí" : "No", tamano == "Grande" ? "Sí" : "No",
            input.Esterilizado ? "Sí" : "No", input.NecesidadesEspeciales ? "Sí" : "No", $"${cuota:F0}"
        ];
        var factores = Variables
            .Select((v, j) => new FactorPrediccion(v, valores[j], Math.Round(_pesos[j] * z[j], 3),
                _pesos[j] * z[j] >= 0 ? "Aumenta la probabilidad" : "Reduce la probabilidad"))
            .OrderByDescending(f => Math.Abs(f.Contribucion))
            .Take(3)
            .ToList();

        // Comprobación: los casos históricos más parecidos y su resultado real
        var similares = _entrenamiento
            .OrderBy(e => Distancia(e.Z, z))
            .Take(Vecinos)
            .Select(e => e.Registro)
            .ToList();
        double coincidencia = 100.0 * similares.Count(s => s.Adoptado30Dias == rapida) / similares.Count;

        double margen = Math.Abs(probabilidad - 0.5);
        string confianza = margen >= 0.35 ? "Alta" : margen >= 0.15 ? "Media" : "Baja";

        string recomendacion = rapida
            ? "Perfil con buena demanda. Publicar su ficha de forma normal y agendar visitas de convivencia pronto."
            : "Riesgo de estancia prolongada. Conviene priorizarla: generar una publicación con IA, incluirla en la próxima campaña " +
              "y, si aplica, ofrecer el descuento para mascotas senior o con necesidades especiales (manual, sección 4.3).";

        return new ResultadoPrediccion(
            PrediccionId: prediccionId,
            Nombre: input.Nombre,
            Probabilidad: Math.Round(probabilidad, 3),
            Clase: rapida ? "Adopción rápida (30 días o menos)" : "Estancia prolongada (más de 30 días)",
            AdopcionRapida: rapida,
            Confianza: confianza,
            Factores: factores,
            CasosSimilares: similares.Select(s => new CasoSimilar(s.Id, s.Tipo, s.Edad, s.Tamano, s.NecesidadesEspeciales, s.DiasEnRefugio, s.Adoptado30Dias)).ToList(),
            CoincidenciaConSimilares: Math.Round(coincidencia, 1),
            DiasPromedioSimilares: Math.Round(similares.Average(s => s.DiasEnRefugio), 1),
            Recomendacion: recomendacion,
            Metricas: Metricas);
    }

    static double[] Vectorizar(RegistroAdopcion r)
        => Vectorizar(r.Tipo, r.Edad, r.Tamano, r.Esterilizado, r.NecesidadesEspeciales, r.Cuota);

    static double[] Vectorizar(string tipo, int edad, string tamano, bool esterilizado, bool especiales, double cuota) =>
    [
        tipo == "Perro" ? 1 : 0,
        edad,
        tamano == "Mediano" ? 1 : 0,
        tamano == "Grande" ? 1 : 0,
        esterilizado ? 1 : 0,
        especiales ? 1 : 0,
        cuota
    ];

    double[] Estandarizar(double[] x) => x.Select((v, j) => (v - _media[j]) / _desviacion[j]).ToArray();

    static double Sigmoide(double v) => 1.0 / (1.0 + Math.Exp(-v));

    static double Producto(double[] a, double[] b)
    {
        double s = 0;
        for (int i = 0; i < a.Length; i++) s += a[i] * b[i];
        return s;
    }

    static double Distancia(double[] a, double[] b)
    {
        double s = 0;
        for (int i = 0; i < a.Length; i++) s += (a[i] - b[i]) * (a[i] - b[i]);
        return s;
    }

    static double Division(double a, double b) => b == 0 ? 0 : a / b;
}
