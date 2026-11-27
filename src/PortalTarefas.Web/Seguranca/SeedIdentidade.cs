using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace PortalTarefas.Web.Seguranca;

/// <summary>
/// R6: seed controlado de roles e usuários de teste, executado só em Development.
/// As senhas NÃO estão no código nem no repositório: são lidas da configuração
/// (User Secrets em desenvolvimento): SeedUsuarios:SenhaUsuario e SeedUsuarios:SenhaAdmin.
/// Sem a senha configurada, o usuário não é criado e um aviso é registrado.
/// Usuários existentes não têm a senha alterada; só papéis e claims que faltarem são acrescentados.
/// </summary>
public static class SeedIdentidade
{
    public const string ChaveSenhaUsuario = "SeedUsuarios:SenhaUsuario";
    public const string ChaveSenhaAdmin = "SeedUsuarios:SenhaAdmin";

    private sealed record UsuarioTeste(string Email, string Papel, string Equipe, string ChaveSenha, string[] Permissoes);

    // Endereços fictícios no domínio reservado .local (não são contas reais).
    private static readonly UsuarioTeste[] Usuarios =
    [
        new("ana@portaltarefas.local", Papeis.Usuario, "Plataforma", ChaveSenhaUsuario, []),
        new("bruno@portaltarefas.local", Papeis.Usuario, "Suporte", ChaveSenhaUsuario, []),
        new("admin@portaltarefas.local", Papeis.Administrador, "Gestao", ChaveSenhaAdmin, [Permissoes.EditarOutrasEquipes])
    ];

    public static async Task AplicarAsync(IServiceProvider servicos, IConfiguration configuracao)
    {
        var logger = servicos.GetRequiredService<ILoggerFactory>().CreateLogger("PortalTarefas.SeedIdentidade");
        var papeis = servicos.GetRequiredService<RoleManager<IdentityRole>>();
        var usuarios = servicos.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var papel in new[] { Papeis.Usuario, Papeis.Administrador })
        {
            if (!await papeis.RoleExistsAsync(papel))
                await papeis.CreateAsync(new IdentityRole(papel));
        }

        foreach (var teste in Usuarios)
        {
            var usuario = await usuarios.FindByEmailAsync(teste.Email);
            if (usuario is null)
            {
                var senha = configuracao[teste.ChaveSenha];
                if (string.IsNullOrWhiteSpace(senha))
                {
                    logger.LogWarning("Usuário de teste {Email} não criado: configure {Chave} em User Secrets.",
                        teste.Email, teste.ChaveSenha);
                    continue;
                }

                usuario = new IdentityUser { UserName = teste.Email, Email = teste.Email, EmailConfirmed = true };
                var criacao = await usuarios.CreateAsync(usuario, senha);
                if (!criacao.Succeeded)
                {
                    // Só os códigos dos erros (ex.: PasswordTooShort); a senha nunca vai para o log.
                    logger.LogError("Usuário de teste {Email} não criado: {Erros}.",
                        teste.Email, string.Join(", ", criacao.Errors.Select(e => e.Code)));
                    continue;
                }
                logger.LogInformation("Usuário de teste {Email} criado com o papel {Papel}.", teste.Email, teste.Papel);
            }

            if (!await usuarios.IsInRoleAsync(usuario, teste.Papel))
                await usuarios.AddToRoleAsync(usuario, teste.Papel);

            var claims = await usuarios.GetClaimsAsync(usuario);
            if (!claims.Any(c => c.Type == TiposClaim.Equipe))
                await usuarios.AddClaimAsync(usuario, new Claim(TiposClaim.Equipe, teste.Equipe));
            foreach (var permissao in teste.Permissoes)
            {
                if (!claims.Any(c => c.Type == TiposClaim.Permissao && c.Value == permissao))
                    await usuarios.AddClaimAsync(usuario, new Claim(TiposClaim.Permissao, permissao));
            }
        }
    }
}
