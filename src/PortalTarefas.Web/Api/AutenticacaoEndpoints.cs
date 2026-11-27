using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.Infraestrutura;
using PortalTarefas.Web.Seguranca;
using ResultadoLogin = Microsoft.AspNetCore.Identity.SignInResult;

namespace PortalTarefas.Web.Api;

/// <summary>
/// R6: autenticação por cookie do Identity (mesma origem). Contrato:
///   POST /api/auth/entrar   204 + cookie | 400 | 401 (mensagem única, sem revelar se a conta existe)
///   POST /api/auth/sair     204 | 401   (troca o carimbo de segurança: o cookie antigo deixa de valer)
///   GET  /api/auth/sessao   200 SessaoDto | 401
///   GET  /api/auth/eventos  200 EventoSegurancaDto[] | 401 | 403 (somente Administrador)
/// </summary>
public static class AutenticacaoEndpoints
{
    public static IEndpointRouteBuilder MapAutenticacaoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auth").WithTags("Autenticacao");

        grupo.MapPost("/entrar", EntrarAsync)
            .AddEndpointFilter<ValidacaoFiltro<LoginDto>>()
            .WithName("Entrar")
            .WithSummary("Autentica com e-mail e senha e emite o cookie de sessão (HttpOnly, Secure, SameSite=Strict).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapPost("/sair", SairAsync)
            .RequireAuthorization(Politicas.LeituraPrivada)
            .WithName("Sair")
            .WithSummary("Encerra a sessão e invalida o cookie emitido.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapGet("/sessao", (ClaimsPrincipal usuario) => TypedResults.Ok(SessaoDto.De(usuario)))
            .RequireAuthorization(Politicas.LeituraPrivada)
            .WithName("ObterSessao")
            .WithSummary("Devolve a identidade, a equipe, os papéis e as permissões da sessão atual.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapGet("/eventos", ListarEventosAsync)
            .RequireAuthorization(Politicas.Administrar)
            .WithName("ListarEventosSeguranca")
            .WithSummary("Últimos 50 eventos de autenticação (somente Administrador).")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> EntrarAsync(
        LoginDto entrada, UserManager<IdentityUser> usuarios, SignInManager<IdentityUser> sessoes,
        PortalTarefasDbContext db, TimeProvider relogio, ILoggerFactory logs, CancellationToken ct)
    {
        var logger = logs.CreateLogger("PortalTarefas.Autenticacao");
        var usuario = await usuarios.FindByEmailAsync(entrada.Email.Trim());

        ResultadoLogin resultado;
        if (usuario is null)
        {
            // Conta inexistente: calcula um hash mesmo assim, para o tempo de resposta não denunciar
            // a diferença entre "e-mail desconhecido" e "senha errada".
            usuarios.PasswordHasher.HashPassword(new IdentityUser(), entrada.Senha);
            resultado = ResultadoLogin.Failed;
        }
        else
        {
            // lockoutOnFailure: true conta as falhas e bloqueia a conta conforme as opções do Identity.
            resultado = await sessoes.PasswordSignInAsync(usuario, entrada.Senha, isPersistent: false, lockoutOnFailure: true);
        }

        var tipo = resultado.Succeeded ? EventoSeguranca.LoginSucesso
            : resultado.IsLockedOut ? EventoSeguranca.LoginBloqueado
            : EventoSeguranca.LoginFalha;
        db.EventosSeguranca.Add(new EventoSeguranca { Tipo = tipo, UsuarioId = usuario?.Id, OcorridoEm = relogio.GetUtcNow() });
        await db.SaveChangesAsync(ct);

        // O log registra só o tipo do evento e o identificador interno; nunca e-mail digitado ou senha.
        logger.LogInformation("Autenticação: {Tipo} (usuário {UsuarioId}).", tipo, usuario?.Id ?? "desconhecido");

        if (resultado.Succeeded)
            return TypedResults.NoContent();

        // Mesma resposta para conta inexistente, senha errada e conta bloqueada.
        return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized,
            title: "Credenciais inválidas.",
            detail: "E-mail ou senha incorretos, ou acesso temporariamente indisponível.");
    }

    private static async Task<NoContent> SairAsync(ClaimsPrincipal principal, UserManager<IdentityUser> usuarios,
        SignInManager<IdentityUser> sessoes, PortalTarefasDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var usuario = await usuarios.GetUserAsync(principal);
        if (usuario is not null)
        {
            // Novo carimbo de segurança: qualquer cópia do cookie atual falha na próxima validação.
            await usuarios.UpdateSecurityStampAsync(usuario);
            db.EventosSeguranca.Add(new EventoSeguranca
            {
                Tipo = EventoSeguranca.Logout, UsuarioId = usuario.Id, OcorridoEm = relogio.GetUtcNow()
            });
            await db.SaveChangesAsync(ct);
        }

        await sessoes.SignOutAsync(); // remove o cookie do navegador
        return TypedResults.NoContent();
    }

    private static async Task<Ok<IReadOnlyList<EventoSegurancaDto>>> ListarEventosAsync(
        PortalTarefasDbContext db, CancellationToken ct)
    {
        var eventos = await db.EventosSeguranca.AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Take(50)
            .ToListAsync(ct);
        return TypedResults.Ok<IReadOnlyList<EventoSegurancaDto>>(eventos.Select(EventoSegurancaDto.De).ToList());
    }
}
