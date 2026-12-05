# 🐾 Refugio Huellitas — Aplicación web con servicios de IA

Proyecto final de **MTW410 · Desarrollo web y móvil con servicios de IA**.
Autora: **Sandra Alejandra García Candelas** (proyecto individual).

Aplicación web en **ASP.NET Core 10 (Razor Pages + API mínima)** con base de datos **SQLite (EF Core)** que ayuda a un refugio de mascotas a:

| Capacidad | Qué hace en la app | Dónde |
|---|---|---|
| 📊 Análisis de datos | Gráficas del historial de 480 adopciones e interpretación del patrón con valores concretos | `/Analisis` · `GET /api/analisis` |
| 🤖 Aprendizaje automático | Regresión logística que predice si una mascota nueva se adoptará en ≤ 30 días; muestra exactitud, matriz de confusión y casos similares | `/Prediccion` · `POST /api/prediccion` |
| 🖥️ Modelo local | **Qwen (Ollama)** responde dudas de adoptantes usando los documentos del refugio | `/Asistente` · `POST /api/documentos/preguntar` |
| ☁️ IA en línea | **Groq** (`openai/gpt-oss-20b`, API compatible con OpenAI) redacta la publicación de adopción de una mascota | `/Publicaciones` · `POST /api/publicaciones` |
| 📖 Documentos | Recupera el pasaje (documento, sección, líneas) que respalda cada respuesta y permite verificarlo | `/Documentos` |
| 🗄️ Base de datos | Guarda y recupera mascotas, adopciones, consultas de IA y predicciones | `/Historial` · `GET /api/consultas` |

---

## 1. Problema, objetivo y usuarios

**Problema.** En el refugio, los perros y gatos senior, de talla grande o con necesidades especiales permanecen mucho más tiempo antes de ser adoptados (en los datos: 116 días promedio de un senior contra 24 de un cachorro). Esto ocupa espacio y eleva el costo de atención. Además, el personal responde una y otra vez las mismas dudas sobre requisitos, cuotas y cuidados, y redactar publicaciones atractivas para cada mascota toma tiempo.

**Objetivo.** Ofrecer una aplicación que (1) muestre con datos qué mascotas tardan más en adoptarse, (2) prediga al ingreso de una mascota si tendrá una estancia prolongada para priorizarla, (3) responda dudas con base en los documentos oficiales del refugio indicando el pasaje que lo respalda y (4) genere publicaciones de adopción con IA.

**Usuarios.**
- **Coordinadora del refugio:** consulta el análisis y las predicciones para decidir a quién priorizar en campañas.
- **Voluntario de redes sociales:** genera y copia publicaciones de adopción.
- **Persona adoptante / voluntario de recepción:** pregunta requisitos, cuotas, devoluciones y cuidados.

## 2. Documentación del proyecto

| Documento | Contenido |
|---|---|
| [docs/requerimientos.md](docs/requerimientos.md) | Requerimientos funcionales y no funcionales, historias de usuario y casos de uso |
| [docs/arquitectura.md](docs/arquitectura.md) | Diagrama de componentes, tareas del cliente y del servidor, recorrido de una solicitud |
| [docs/contrato-api.md](docs/contrato-api.md) | Contrato de la operación `POST /api/documentos/preguntar` (y resumen de los demás endpoints) |
| [docs/pruebas.md](docs/pruebas.md) | Casos de prueba, resultados esperados y evidencias |
| [docs/guia-de-uso.md](docs/guia-de-uso.md) | Guía breve de uso y guion de la demostración |

## 3. Requisitos para ejecutar

| Herramienta | Versión | Para qué |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 | Compilar y ejecutar la aplicación |
| [Ollama](https://ollama.com/download) | reciente | Ejecutar el modelo local Qwen |
| Clave de [Groq](https://console.groq.com/keys) | gratuita, sin tarjeta | Servicio de IA en línea |

> La aplicación funciona aunque falte Ollama o el token: el análisis, el modelo de predicción, la búsqueda en documentos y la base de datos siguen operando, y las funciones de IA generativa muestran un mensaje claro (HTTP 503) indicando qué falta.

## 4. Instalación y ejecución

```bash
# 1) Clonar el repositorio
git clone <URL_DEL_REPOSITORIO>
cd <carpeta_del_repositorio>

# 2) Modelo local: descargar Qwen y dejar Ollama activo
ollama pull qwen2.5:3b
ollama serve            # en macOS basta con tener abierta la app de Ollama

# 3) Servicio en línea: guardar el token SIN subirlo a GitHub (user-secrets)
cd RefugioMascotas.Web
dotnet user-secrets set "IAEnLinea:ApiKey" "gsk_xxxxxxxxxxxxxxxxx"

# 4) Ejecutar (la base de datos SQLite se crea sola con las migraciones)
dotnet run --launch-profile http
```

Abrir **http://localhost:5080**.

### Configuración (`RefugioMascotas.Web/appsettings.json`)

```json
"Ollama":    { "BaseUrl": "http://localhost:11434", "Modelo": "qwen2.5:3b" },
"IAEnLinea": { "Proveedor": "Groq", "BaseUrl": "https://api.groq.com/openai/v1",
               "Modelo": "openai/gpt-oss-20b", "ApiKey": "" }
```

- Para usar **Hugging Face** en lugar de Groq: `Proveedor = Hugging Face`, `BaseUrl = https://router.huggingface.co/v1` y un token `hf_…` (requiere créditos de Inference Providers; las cuentas gratuitas tienen muy pocos).
- Para usar **OpenAI** en lugar de Groq: `BaseUrl = https://api.openai.com/v1`, `Modelo = gpt-4o-mini` y la clave de OpenAI en `IAEnLinea:ApiKey`.
- Para usar otro modelo local (por ejemplo `qwen3:4b`), cambia `Ollama:Modelo` y descárgalo con `ollama pull`.
- También puedes pasar la clave como variable de entorno: `export IAEnLinea__ApiKey=gsk_xxx`.

## 5. Archivos de ejemplo incluidos

| Archivo | Descripción |
|---|---|
| `RefugioMascotas.Web/Datos/historial_adopciones.csv` | 480 adopciones (ene 2025 – nov 2026). **Datos simulados** para fines académicos, generados con patrones realistas (edad, talla, esterilización, necesidades especiales, temporada). |
| `RefugioMascotas.Web/Documentos/manual_adopcion.md` | Manual de adopción del refugio: requisitos, proceso, cuotas, descuentos, devoluciones. |
| `RefugioMascotas.Web/Documentos/guia_cuidados.md` | Guía de cuidados para los primeros días en casa. |
| `RefugioMascotas.Web/RefugioMascotas.Web.http` | Solicitudes listas para probar cada endpoint (válidas e inválidas) desde VS Code / Rider / Visual Studio. |

## 6. Estructura del repositorio

```
RefugioMascotas.Web/            ← aplicación entregada
├── Program.cs                  configuración, inyección de dependencias y migraciones
├── Endpoints/                  API: mascotas, adopciones e IA (validación en servidor)
├── Services/
│   ├── HistorialAdopciones.cs  lectura del CSV
│   ├── AnalisisService.cs      indicadores, series de gráficas e interpretación
│   ├── ModeloAdopcion.cs       regresión logística: entrenamiento, evaluación y predicción
│   ├── BaseConocimiento.cs     fragmentación de documentos + búsqueda BM25
│   ├── ModelosLenguaje.cs      clientes de Ollama (local) y Groq/OpenAI (en línea)
│   └── AsistenteIA.cs          orquesta preguntas documentales y publicaciones; guarda en BD
├── Data/ · Migrations/         EF Core + SQLite
├── Pages/                      Razor Pages (Análisis, Predicción, Asistente, Publicaciones, Documentos, Historial…)
├── Datos/ · Documentos/        archivos de ejemplo
└── wwwroot/js/site.js          llamadas a la API y visualización de solicitud/respuesta
docs/                           documentación del proyecto
```

## 7. Tecnologías

ASP.NET Core 10 · Razor Pages · Minimal APIs · Entity Framework Core 10 + SQLite · Chart.js · Bootstrap 5 · Ollama + Qwen 2.5 · Groq (API compatible con OpenAI). El modelo de aprendizaje automático y la búsqueda BM25 están implementados en C# sin librerías externas.
