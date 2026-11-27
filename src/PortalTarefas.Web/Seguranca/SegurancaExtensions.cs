using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using PortalTarefas.Web.Infraestrutura;

namespace PortalTarefas.Web.Seguranca;

/// <summary>
/// R6: registro do ASP.NET Core Identity, do cookie de autenticação e das políticas de autorização.
/// Esquema escolhido: cookie do Identity, porque a SPA é servida pela própria API (mesma origem).
/// </summary>
public static class SegurancaExtensions
{
    public const string NomeCookie = "__Host-PortalTarefas";

    public static IServiceCollection AddSeguranca(this IServiceCollection servicos)
    {
        servicos.AddIdentity<IdentityUser, IdentityRole>(o =>
            {
                // Senha: mantém todos os requisitos padrão (dígito, minúscula, maiúscula e símbolo)
                // e aumenta o tamanho mínimo de 6 para 10. Nenhum controle foi desativado.
                o.Password.RequiredLength = 10;

                // Bloqueio após 5 tentativas erradas, por 5 minutos (valor curto por ser ambiente didático).
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                o.Lockout.AllowedForNewUsers = true;

                o.User.RequireUniqueEmail = true;
                // Confirmação de e-mail desligada de forma explícita: os usuários de teste são criados
                // pelo seed já com EmailConfirmed = true e não há envio de e-mail neste projeto.
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<PortalTarefasDbContext>();

        // O carimbo de segurança é conferido em toda requisição. Assim, um cookie copiado antes do
        // logout é rejeitado logo depois dele (o logout troca o carimbo). Custo: uma consulta ao banco
        // por requisição autenticada.
        servicos.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

        servicos.ConfigureApplicationCookie(o =>
        {
            // Prefixo __Host-: o navegador só aceita o cookie com Secure, Path=/ e sem Domain.
            o.Cookie.Name = NomeCookie;
            o.Cookie.Path = "/";
            o.Cookie.HttpOnly = true;                          // inacessível a scripts (document.cookie)
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always; // só trafega por HTTPS
            o.Cookie.SameSite = SameSiteMode.Strict;           // não é enviado em requisições de outros sites (CSRF)
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = true;

            // API: em vez de redirecionar para uma página de login, devolve 401 (não autenticado)
            // ou 403 (autenticado sem permissão). O UseStatusCodePages completa com Problem Details.
            o.Events.OnRedirectToLogin = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            o.Events.OnRedirectToAccessDenied = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        servicos.AddSingleton<IAuthorizationHandler, EquipeOuPermissaoHandler>();
        servicos.AddAuthorizationBuilder()
            .AddPolicy(Politicas.LeituraPrivada, p => p.RequireAuthenticatedUser())
            .AddPolicy(Politicas.CriarTarefa, p => p.RequireRole(Papeis.Usuario, Papeis.Administrador))
            .AddPolicy(Politicas.EditarTarefa, p => p.RequireRole(Papeis.Usuario, Papeis.Administrador))
            .AddPolicy(Politicas.EditarTarefaDaEquipe, p => p.AddRequirements(new EquipeOuPermissaoRequirement()))
            .AddPolicy(Politicas.Administrar, p => p.RequireRole(Papeis.Administrador));

        return servicos;
    }
}
