using System.Reflection;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Indica se a aplicação foi iniciada pela geração do documento OpenAPI durante o build
/// (Microsoft.Extensions.ApiDescription.Server executa o Program com um servidor simulado
/// por meio do processo GetDocument.Insider). Nesse modo não há banco nem User Secrets disponíveis,
/// então a inicialização não pode exigir connection string nem aplicar migrations.
/// </summary>
public static class GeracaoDocumento
{
    public static bool EmAndamento { get; } =
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
