using System.Runtime.InteropServices;

namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>Resposta do endpoint de diagnóstico, igual nas versões Minimal API e MVC.</summary>
public sealed record DiagnosticoInfo(string Abordagem, string Ambiente, string Runtime, DateTimeOffset HoraServidor)
{
    public static DiagnosticoInfo Criar(string abordagem, IHostEnvironment ambiente, TimeProvider relogio) =>
        new(abordagem, ambiente.EnvironmentName, RuntimeInformation.FrameworkDescription, relogio.GetLocalNow());
}
