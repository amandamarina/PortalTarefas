using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Api;
using PortalTarefas.Web.Capacidade;
using PortalTarefas.Web.Configuracao;
using PortalTarefas.Web.Filtros;
using PortalTarefas.Web.Infraestrutura;
using PortalTarefas.Web.Observabilidade;
using PortalTarefas.Web.Pipeline;
using PortalTarefas.Web.Resiliencia;
using PortalTarefas.Web.Seguranca;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Serviços ----------

// Logs no console em linha única, com o escopo de correlação visível.
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.IncludeScopes = true;
    o.TimestampFormat = "HH:mm:ss.fff ";
});
// R7: cada comando SQL deixa de ser log Information (ficava duplicado com o registro da requisição);
// a visibilidade do banco passa a vir dos spans do Npgsql no tracing. Avisos e erros continuam no log.
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
// R7: o HttpClient registrava início e fim de cada chamada além do span; fica só Warning ou acima.
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);

// Problem Details (RFC 9457) para respostas de erro, com o identificador de correlação.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    if (ctx.HttpContext.Items.TryGetValue(CorrelacaoMiddleware.ChaveItem, out var id))
        ctx.ProblemDetails.Extensions["correlationId"] = id;
});

// Falhas de binding (JSON malformado, valor de query inválido) viram 400, e não exceção.
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

// Enums trafegam como texto ("Pendente") nas Minimal APIs e nos controllers.
// R5: números só como números JSON (Strict). O padrão web aceita "10" como texto, e isso fazia o
// documento OpenAPI descrever inteiros como "integer ou string", gerando tipos genéricos no cliente TypeScript.
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

// R2: MVC com views. O filtro de registro é global porque é transversal:
// vale para toda ação MVC, sem repetir atributo em cada controller.
builder.Services.AddControllersWithViews(o => o.Filters.Add<RegistroAcaoFiltro>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS: política nomeada que só aceita as origens configuradas (Vite em desenvolvimento, só leitura anônima).
// R6: sem AllowCredentials. O cookie de sessão nunca é aceito em chamadas de outra origem; a SPA autenticada
// é servida pela própria API (mesma origem), em /app.
const string PoliticaCors = "FrontendLocal";
var origens = builder.Configuration.GetSection("Cors:OrigensPermitidas").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(PoliticaCors, p => p
    .WithOrigins(origens)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Content-Type", CorrelacaoMiddleware.Cabecalho)
    .WithExposedHeaders("Location", CorrelacaoMiddleware.Cabecalho)));

builder.Services.AddSingleton(TimeProvider.System);

// R8: opções externas validadas na inicialização (connection string obrigatória, URL do calendário).
builder.Services.AddOpcoesValidadas();

// R3: EF Core + PostgreSQL (DbContext em pool, serviço de tarefas e consultas do painel).
builder.Services.AddPersistencia(builder.Configuration);

// R6: ASP.NET Core Identity (usuários, roles e claims no mesmo banco), cookie de sessão e políticas.
builder.Services.AddSeguranca();

// R7: OpenTelemetry + Health Checks, cliente resiliente da dependência e controles de capacidade.
builder.Services.AddObservabilidade(builder.Configuration, builder.Environment);
builder.Services.AddResilienciaCalendario(builder.Configuration);
builder.Services.AddCapacidade();
builder.Services.AddSingleton<EstadoSimulacao>();

// R4: documento OpenAPI do contrato da API. Versão 3.0 por compatibilidade com o gerador NSwag;
// só entram os grupos /api/tarefas e /api/painel (diagnóstico e páginas MVC ficam fora do contrato).
builder.Services.AddOpenApi("v1", o =>
{
    o.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0;
    o.ShouldInclude = d => d.RelativePath is { } rota
        && (rota.StartsWith("api/tarefas", StringComparison.Ordinal) || rota.StartsWith("api/painel", StringComparison.Ordinal)
            || rota.StartsWith("api/auth", StringComparison.Ordinal));
    o.AddDocumentTransformer((documento, _, _) =>
    {
        documento.Info.Title = "PortalTarefas API";
        documento.Info.Version = "v1";
        documento.Info.Description = "API REST de tarefas: CRUD, paginação, ordenação por lista permitida, filtros, " +
            "concorrência otimista (409) e erros no formato Problem Details (RFC 9457).";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// R3: em Development, aplica migrations pendentes e executa o seed idempotente a cada inicialização.
// Na geração do OpenAPI durante o build (R4) não há banco: o passo é ignorado.
// R8: fora de Development, migrations só com Banco__AplicarMigracoes=true (usado no ambiente de teste do CI);
// os usuários de teste (R6) continuam restritos a Development.
var aplicarMigracoes = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Banco:AplicarMigracoes");
if (aplicarMigracoes && !GeracaoDocumento.EmAndamento)
{
    using var escopo = app.Services.CreateScope();
    await escopo.ServiceProvider.GetRequiredService<PortalTarefasDbContext>().Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
        await SeedIdentidade.AplicarAsync(escopo.ServiceProvider, app.Configuration);
}

// ---------- Pipeline (a ordem importa) ----------
// R7: os marcadores do R1 viraram opcionais (Diagnostico:MarcadoresPipeline=true), pois repetiam
// o mesmo evento em cada camada do pipeline.
var marcar = app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Diagnostico:MarcadoresPipeline");

app.UseCorrelacao();          // 1. identificador de correlação (mais externo: cobre tudo, inclusive erros)
app.UseRegistroRequisicao();  // 2. log de método, caminho, status final e duração
app.UseExceptionHandler();    // 3. exceções viram Problem Details 500, sem detalhes internos
app.UseStatusCodePages();     // 4. respostas de erro sem corpo (ex.: 404 de rota) ganham Problem Details
if (marcar) app.UseMarcadorPipeline("5 HttpsRedirection");
// 5. HTTP -> HTTPS. R7: exceto a dependência simulada (/simulacao, só em Development), chamada pela
// própria API por HTTP de loopback porque o HttpClient do .NET não confia no certificado de desenvolvimento.
app.UseWhen(c => !(app.Environment.IsDevelopment() && c.Request.Path.StartsWithSegments("/simulacao")),
    ramo => ramo.UseHttpsRedirection());
if (marcar) app.UseMarcadorPipeline("6 StaticFiles");
app.UseStaticFiles();         // 6. arquivos de wwwroot (CSS) encerram a requisição aqui
if (marcar) app.UseMarcadorPipeline("7 Routing");
app.UseRouting();             // 7. escolhe o endpoint
if (marcar) app.UseMarcadorPipeline("8 Cors");
app.UseCors(PoliticaCors);    // 8. aplica a política CORS ao endpoint escolhido
if (marcar) app.UseMarcadorPipeline("9 Authentication");
app.UseAuthentication();      // 9. lê o cookie e monta o usuário (claims); confere o carimbo de segurança
if (marcar) app.UseMarcadorPipeline("10 Authorization");
app.UseAuthorization();       // 10. aplica a política do endpoint: 401 sem sessão, 403 sem permissão
app.UseRateLimiter();         // 11. R7: limite por endpoint (429 com Retry-After)
app.UseOutputCache();         // 12. R7: cache de saída das leituras públicas marcadas
if (marcar) app.UseMarcadorPipeline("13 Endpoint");

// ---------- Endpoints ----------
// Endpoints da unidade anterior, mantidos em grupos próprios.
app.MapGroup("/api/tarefas").MapTarefasEndpoints();
app.MapPainelEndpoints();
app.MapAutenticacaoEndpoints();
app.MapCalendarioEndpoints();
app.MapSaude();               // R7: /health/live e /health/ready
app.MapDiagnosticoEndpoints(app.Environment);
app.MapControllers();

// R4: documento OpenAPI em /openapi/v1.json e interface Scalar em /scalar, só em Development.
// O contrato versionado no repositório é o arquivo contratos/PortalTarefas.Web.json, gerado no build.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapSimulacaoCalendario(); // R7: dependência simulada para os testes de resiliência
}

// R2: rota convencional das páginas MVC; "/" abre a lista de tarefas.
app.MapControllerRoute(name: "default", pattern: "{controller=Tarefas}/{action=Index}/{id?}");

// R6: SPA React publicada em wwwroot/app (npm run build). Rotas do cliente (/app/entrar, /app/tarefas/1)
// caem no index.html; arquivos reais (/app/assets/...) são servidos pelo UseStaticFiles.
app.MapFallbackToFile("app/{*caminho:nonfile}", "app/index.html");

app.Run();
