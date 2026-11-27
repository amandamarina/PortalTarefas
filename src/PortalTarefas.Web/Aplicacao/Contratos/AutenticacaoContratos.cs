using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.Seguranca;

namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>Corpo do login. A senha só trafega neste POST, por HTTPS, e nunca é registrada em log.</summary>
public sealed class LoginDto
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail em formato válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    public string Senha { get; set; } = string.Empty;
}

/// <summary>
/// Dados da sessão atual para a SPA (restauração de sessão e exibição de ações).
/// Não contém o cookie nem qualquer segredo: só identidade, equipe, papéis e permissões.
/// </summary>
public sealed record SessaoDto
{
    public required string Email { get; init; }
    public required string Equipe { get; init; }
    public required IReadOnlyList<string> Papeis { get; init; }
    public required IReadOnlyList<string> Permissoes { get; init; }

    public static SessaoDto De(ClaimsPrincipal usuario) => new()
    {
        Email = usuario.Identity?.Name ?? string.Empty,
        Equipe = usuario.FindFirstValue(TiposClaim.Equipe) ?? string.Empty,
        Papeis = usuario.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
        Permissoes = usuario.FindAll(TiposClaim.Permissao).Select(c => c.Value).ToList()
    };
}

/// <summary>Evento de autenticação exposto apenas a administradores.</summary>
public sealed record EventoSegurancaDto
{
    public required long Id { get; init; }
    public required string Tipo { get; init; }
    public required string? UsuarioId { get; init; }
    public required DateTimeOffset OcorridoEm { get; init; }

    public static EventoSegurancaDto De(EventoSeguranca e) => new()
    {
        Id = e.Id,
        Tipo = e.Tipo,
        UsuarioId = e.UsuarioId,
        OcorridoEm = e.OcorridoEm
    };
}
