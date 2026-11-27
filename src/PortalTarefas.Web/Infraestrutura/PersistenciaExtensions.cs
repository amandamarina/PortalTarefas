using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Configuracao;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Ponto único de registro da persistência. Trocar de provedor (por exemplo, para SQL Server)
/// exige mudar apenas o UseNpgsql daqui e o token de concorrência em TarefaConfiguracao.
/// R8: a connection string vem de OpcoesBanco, validada na inicialização (ValidateOnStart): sem ela, a
/// aplicação não sobe e a mensagem cita só o nome da configuração. Nenhum valor fica no código.
/// </summary>
public static class PersistenciaExtensions
{
    public const string NomeConexao = "PortalTarefas";

    public static IServiceCollection AddPersistencia(this IServiceCollection servicos, IConfiguration configuracao)
    {
        // R4: na geração do OpenAPI durante o build, nenhuma conexão é aberta; basta um valor sem senha
        // para que o DbContext possa ser registrado (os endpoints só são descritos, não executados).
        if (GeracaoDocumento.EmAndamento)
            servicos.PostConfigure<OpcoesBanco>(o => o.PortalTarefas ??= "Host=localhost;Database=geracao-openapi");

        // Pooling de contexto: reaproveita instâncias do DbContext (o Npgsql já faz pooling de conexões).
        servicos.AddDbContextPool<PortalTarefasDbContext>((provedor, opcoes) => opcoes
            .UseNpgsql(provedor.GetRequiredService<IOptions<OpcoesBanco>>().Value.PortalTarefas)
            .UseSeeding((contexto, _) => SeedDados.Aplicar(contexto))
            .UseAsyncSeeding((contexto, _, ct) => SeedDados.AplicarAsync(contexto, ct)));

        servicos.AddScoped<ITarefaService, TarefaServiceEf>();
        servicos.AddScoped<IPainelConsultas, PainelConsultas>();
        return servicos;
    }
}
