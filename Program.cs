using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RefugioMascotas.Web.Data;
using RefugioMascotas.Web.Endpoints;
using RefugioMascotas.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// Base de datos relacional (SQLite + EF Core)
builder.Services.AddDbContext<RefugioDB>(o => o
    .UseSqlite(builder.Configuration.GetConnectionString("Refugio"))
    .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddScoped<IPetRepository, EfPetRepository>();

// Datos, análisis y modelo de aprendizaje automático (se cargan y entrenan una sola vez)
builder.Services.AddSingleton<HistorialAdopciones>();
builder.Services.AddSingleton<AnalisisService>();
builder.Services.AddSingleton<ModeloAdopcion>();

// Documentos como fuente de conocimiento
builder.Services.AddSingleton<BaseConocimiento>();

// Modelos de lenguaje: local (Ollama + Qwen) y en línea (Groq, Hugging Face u OpenAI)
builder.Services.Configure<OllamaOpciones>(builder.Configuration.GetSection("Ollama"));
builder.Services.Configure<IAEnLineaOpciones>(builder.Configuration.GetSection("IAEnLinea"));
builder.Services.AddHttpClient<ModeloLocalOllama>(c =>
    c.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("Ollama:TimeoutSegundos", 180)));
builder.Services.AddHttpClient<ModeloEnLinea>(c =>
    c.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("IAEnLinea:TimeoutSegundos", 60)));
builder.Services.AddScoped<AsistenteIA>();

var app = builder.Build();

// Crea o actualiza la base de datos al iniciar (aplica las migraciones pendientes)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<RefugioDB>().Database.Migrate();
}

// Entrena el modelo y carga los documentos al arrancar, no en la primera solicitud
app.Services.GetRequiredService<ModeloAdopcion>();
app.Services.GetRequiredService<BaseConocimiento>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/NotFound");

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapPetEndpoints();
app.MapAdoptionEndpoints();
app.MapIaEndpoints();

app.Run();
