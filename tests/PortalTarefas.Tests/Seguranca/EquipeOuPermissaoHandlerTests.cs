using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.Seguranca;

namespace PortalTarefas.Tests.Seguranca;

/// <summary>R6: regra da política "EditarTarefaDaEquipe" (claims de equipe e de permissão).</summary>
public sealed class EquipeOuPermissaoHandlerTests
{
    private static async Task<bool> AvaliarAsync(ClaimsPrincipal usuario, string equipeDaTarefa)
    {
        var requisito = new EquipeOuPermissaoRequirement();
        var contexto = new AuthorizationHandlerContext([requisito], usuario, new Tarefa { Equipe = equipeDaTarefa });
        await new EquipeOuPermissaoHandler().HandleAsync(contexto);
        return contexto.HasSucceeded;
    }

    private static ClaimsPrincipal Autenticado(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "teste"));

    [Fact]
    public async Task Usuario_da_mesma_equipe_pode_editar() =>
        Assert.True(await AvaliarAsync(Autenticado(new Claim(TiposClaim.Equipe, "Plataforma")), "Plataforma"));

    [Fact]
    public async Task Usuario_de_outra_equipe_sem_permissao_nao_pode_editar() =>
        Assert.False(await AvaliarAsync(Autenticado(new Claim(TiposClaim.Equipe, "Suporte")), "Plataforma"));

    [Fact]
    public async Task Permissao_para_outras_equipes_libera_a_edicao() =>
        Assert.True(await AvaliarAsync(Autenticado(
            new Claim(TiposClaim.Equipe, "Gestao"),
            new Claim(TiposClaim.Permissao, Permissoes.EditarOutrasEquipes)), "Plataforma"));

    [Fact]
    public async Task Usuario_anonimo_nao_pode_editar_mesmo_com_a_claim() =>
        // Identidade sem authenticationType = não autenticada, ainda que traga a claim de equipe.
        Assert.False(await AvaliarAsync(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(TiposClaim.Equipe, "Plataforma")])), "Plataforma"));
}
