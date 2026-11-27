namespace PortalTarefas.Web.Dominio;

/// <summary>
/// R6 (extensão): auditoria de autenticação. Guarda só o tipo do evento, o identificador interno
/// do usuário (quando a conta existe) e a data. Nunca guarda senha, cookie, e-mail digitado ou IP.
/// </summary>
public sealed class EventoSeguranca
{
    public const string LoginSucesso = "LoginSucesso";
    public const string LoginFalha = "LoginFalha";
    public const string LoginBloqueado = "LoginBloqueado";
    public const string Logout = "Logout";

    public long Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string? UsuarioId { get; set; }
    public DateTimeOffset OcorridoEm { get; set; }
}
