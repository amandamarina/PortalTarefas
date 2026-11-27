using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Aplicacao;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Ponto único de registro da persistência. Trocar de provedor (por exemplo, para SQL Server)
/// exige mudar apenas o UseNpgsql daqui e o token de concorrência em TarefaConfiguracao.
/// </summary>
public static class PersistenciaExtensions
{
    public const string NomeConexao = "PortalTarefas";

    public static IServiceCollection AddPersistencia(this IServiceCollection servicos, IConfiguration configuracao)
    {
        var conexao = configuracao.GetConnectionString(NomeConexao);

        // R4: na geração do OpenAPI durante o build, nenhuma conexão é aberta; basta um valor sem senha
        // para que o DbContext possa ser registrado (os endpoints só são descritos, não executados).
        if (string.IsNullOrWhiteSpace(conexao) && GeracaoDocumento.EmAndamento)
            conexao = "Host=localhost;Database=geracao-openapi";

        if (string.IsNullOrWhiteSpace(conexao))
            throw new InvalidOperationException(
                $"A connection string '{NomeConexao}' não foi configurada. Em desenvolvimento, use User Secrets; " +
                $"em outros ambientes, a variável ConnectionStrings__{NomeConexao}.");

        // Pooling de contexto: reaproveita instâncias do DbContext (o Npgsql já faz pooling de conexões).
        servicos.AddDbContextPool<PortalTarefasDbContext>(opcoes => opcoes
            .UseNpgsql(conexao)
            .UseSeeding((contexto, _) => SeedDados.Aplicar(contexto))
            .UseAsyncSeeding((contexto, _, ct) => SeedDados.AplicarAsync(contexto, ct)));

        servicos.AddScoped<ITarefaService, TarefaServiceEf>();
        servicos.AddScoped<IPainelConsultas, PainelConsultas>();
        return servicos;
    }
}
