using System.Reflection;
using System.Text.Json.Serialization;
using EstoqueApi.Data;
using EstoqueApi.Endpoints;
using EstoqueApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Banco de dados ----------
// "Postgres" (padrão) ou "InMemory" (demonstração sem banco e testes de integração).
string provider = builder.Configuration["Database:Provider"] ?? "Postgres";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        options.UseInMemoryDatabase(builder.Configuration["Database:Name"] ?? "estoque");
    else
        options.UseNpgsql(builder.Configuration.GetConnectionString("Estoque"));
});

// ---------- Serviços ----------
builder.Services.AddScoped<ProdutoService>();
builder.Services.AddScoped<EstoqueService>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Estoque API", Version = "v1", Description = "Controle de produtos e movimentações de estoque" });
    string xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------- Pipeline ----------
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

app.UseSwagger();
app.UseSwaggerUI(c => c.DocumentTitle = "Estoque API");

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapHealthChecks("/health");
app.MapProdutos();
app.MapEstoque();

// Cria o banco (se necessário) e popula com dados de exemplo.
if (app.Configuration.GetValue("Database:Inicializar", true))
{
    using IServiceScope scope = app.Services.CreateScope();
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (app.Configuration.GetValue("Database:DadosDeExemplo", true))
        DadosIniciais.Popular(db);
}

app.Run();

/// <summary>Exposto para os testes de integração com WebApplicationFactory.</summary>
public partial class Program { }
