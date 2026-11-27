using System.ComponentModel.DataAnnotations;

namespace PortalTarefas.Web.Configuracao;

/// <summary>
/// R8: opções lidas da configuração externa (appsettings por ambiente, variáveis de ambiente ou User Secrets)
/// e validadas na inicialização. Se faltar algo obrigatório, a aplicação não sobe e a mensagem cita apenas
/// o NOME da configuração, nunca o valor.
/// </summary>
public sealed class OpcoesBanco
{
    public const string Secao = "ConnectionStrings";

    [Required(ErrorMessage = "Configuração obrigatória ausente: ConnectionStrings:PortalTarefas " +
        "(em desenvolvimento, User Secrets; fora dele, a variável ConnectionStrings__PortalTarefas).")]
    public string? PortalTarefas { get; set; }
}

public sealed class OpcoesCalendario
{
    public const string Secao = "Dependencias:Calendario";

    /// <summary>Endereço do serviço de calendário. Opcional fora de Development (sem ele, o readiness não o verifica).</summary>
    [Url(ErrorMessage = "Dependencias:Calendario:Endereco deve ser uma URL absoluta.")]
    public string? Endereco { get; set; }
}

public static class ConfiguracaoExtensions
{
    public static IServiceCollection AddOpcoesValidadas(this IServiceCollection servicos)
    {
        servicos.AddOptions<OpcoesBanco>()
            .BindConfiguration(OpcoesBanco.Secao)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        servicos.AddOptions<OpcoesCalendario>()
            .BindConfiguration(OpcoesCalendario.Secao)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return servicos;
    }
}
