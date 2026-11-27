using Microsoft.AspNetCore.Authorization;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Seguranca;

/// <summary>Requisito da política "EditarTarefaDaEquipe" (avaliada com a tarefa como recurso).</summary>
public sealed class EquipeOuPermissaoRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// Autorização baseada em recurso e em claims: o usuário pode editar a tarefa se a claim "equipe"
/// for igual à equipe da tarefa, ou se tiver a claim "permissao" = "tarefas:editar-outras-equipes".
/// Sem nenhuma das duas, o requisito não é atendido e a resposta é 403.
/// </summary>
public sealed class EquipeOuPermissaoHandler : AuthorizationHandler<EquipeOuPermissaoRequirement, Tarefa>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext contexto,
        EquipeOuPermissaoRequirement requisito, Tarefa tarefa)
    {
        var usuario = contexto.User;
        if (usuario.Identity?.IsAuthenticated == true &&
            (usuario.HasClaim(TiposClaim.Equipe, tarefa.Equipe) ||
             usuario.HasClaim(TiposClaim.Permissao, Permissoes.EditarOutrasEquipes)))
        {
            contexto.Succeed(requisito);
        }

        return Task.CompletedTask;
    }
}
