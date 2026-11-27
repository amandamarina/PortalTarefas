using Dapper;
using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>Consulta do painel implementada com EF Core (LINQ) e com Dapper (SQL escrito à mão).</summary>
public sealed class PainelConsultas(PortalTarefasDbContext db) : IPainelConsultas
{
    // EF Core: projeção direta para o DTO, sem rastreamento; o EF gera um único SELECT com agregações.
    public async Task<PainelDto> ObterComEfCoreAsync(DateOnly hoje, CancellationToken ct = default)
    {
        var painel = await db.Tarefas.AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new PainelDto(
                g.Count(),
                g.Count(t => t.Situacao == SituacaoTarefa.Pendente),
                g.Count(t => t.Situacao == SituacaoTarefa.EmAndamento),
                g.Count(t => t.Situacao == SituacaoTarefa.Concluida),
                g.Count(t => t.Prazo < hoje && t.Situacao != SituacaoTarefa.Concluida)))
            .SingleOrDefaultAsync(ct); // um único grupo (ou nenhum): Single não gera o aviso 10103 do EF
        return painel ?? new PainelDto(0, 0, 0, 0, 0);
    }

    // Dapper: mesmo resultado com SQL explícito. Todos os valores entram como parâmetros (@...),
    // nunca por interpolação de texto. Usa a mesma conexão (e o mesmo pool) do EF Core.
    private const string SqlPainel = """
        SELECT COUNT(*)::int                                                   AS "Total",
               COUNT(*) FILTER (WHERE "Situacao" = @Pendente)::int              AS "Pendentes",
               COUNT(*) FILTER (WHERE "Situacao" = @EmAndamento)::int           AS "EmAndamento",
               COUNT(*) FILTER (WHERE "Situacao" = @Concluida)::int             AS "Concluidas",
               COUNT(*) FILTER (WHERE "Prazo" < @Hoje AND "Situacao" <> @Concluida)::int AS "Vencidas"
        FROM "Tarefas"
        """;

    public async Task<PainelDto> ObterComDapperAsync(DateOnly hoje, CancellationToken ct = default)
    {
        var parametros = new
        {
            Pendente = nameof(SituacaoTarefa.Pendente),
            EmAndamento = nameof(SituacaoTarefa.EmAndamento),
            Concluida = nameof(SituacaoTarefa.Concluida),
            Hoje = hoje.ToDateTime(TimeOnly.MinValue)
        };
        var conexao = db.Database.GetDbConnection();
        return await conexao.QuerySingleAsync<PainelDto>(new CommandDefinition(SqlPainel, parametros, cancellationToken: ct));
    }
}
