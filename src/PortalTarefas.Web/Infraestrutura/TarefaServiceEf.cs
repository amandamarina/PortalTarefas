using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>Serviço de tarefas assíncrono baseado em EF Core.</summary>
public sealed class TarefaServiceEf(PortalTarefasDbContext db, TimeProvider relogio, ILogger<TarefaServiceEf> logger)
    : ITarefaService
{
    // Leituras sem rastreamento: os objetos não serão alterados por este contexto.
    public async Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default)
    {
        var consulta = db.Tarefas.AsNoTracking();
        if (situacao is not null)
            consulta = consulta.Where(t => t.Situacao == situacao);
        if (!string.IsNullOrWhiteSpace(busca))
            consulta = consulta.Where(t => EF.Functions.ILike(t.Titulo, $"%{busca}%")); // vira parâmetro SQL
        return await consulta.OrderBy(t => t.Id).ToListAsync(ct);
    }

    // R4: tudo (filtro, contagem, ordenação, Skip/Take e projeção) vira SQL; só a página é materializada.
    public async Task<PaginaTarefasDto> ConsultarAsync(ConsultaTarefas c, CancellationToken ct = default)
    {
        var consulta = db.Tarefas.AsNoTracking();
        if (c.Situacao is not null)
            consulta = consulta.Where(t => t.Situacao == c.Situacao);
        if (c.Prioridade is not null)
            consulta = consulta.Where(t => t.Prioridade == c.Prioridade);
        if (c.Busca is not null)
            consulta = consulta.Where(t => EF.Functions.ILike(t.Titulo, $"%{c.Busca}%"));

        var total = await consulta.CountAsync(ct);

        // Lista permitida traduzida para expressões fixas: o nome vindo da URL nunca entra no SQL.
        var ordenada = c.OrdenarPor switch
        {
            CampoOrdenacao.Titulo => Ordenar(consulta, t => t.Titulo, c.Descendente),
            CampoOrdenacao.Prazo => Ordenar(consulta, t => t.Prazo, c.Descendente),
            CampoOrdenacao.CriadaEm => Ordenar(consulta, t => t.CriadaEm, c.Descendente),
            _ => Ordenar(consulta, t => t.Id, c.Descendente)
        };
        // Desempate pelo Id: a ordem fica estável entre páginas mesmo com valores repetidos.
        if (c.OrdenarPor != CampoOrdenacao.Id)
            ordenada = c.Descendente ? ordenada.ThenByDescending(t => t.Id) : ordenada.ThenBy(t => t.Id);

        var concluida = SituacaoTarefa.Concluida;
        var itens = await ordenada
            .Skip((c.Pagina - 1) * c.Tamanho)
            .Take(c.Tamanho)
            .Select(t => new TarefaResumoDto
            {
                Id = t.Id,
                Titulo = t.Titulo,
                Situacao = t.Situacao,
                Prioridade = t.Prioridade,
                Prazo = t.Prazo,
                Vencida = t.Prazo < c.Hoje && t.Situacao != concluida
            })
            .ToListAsync(ct);

        return new PaginaTarefasDto
        {
            Itens = itens,
            Pagina = c.Pagina,
            Tamanho = c.Tamanho,
            TotalItens = total,
            TotalPaginas = (int)Math.Ceiling(total / (double)c.Tamanho)
        };
    }

    private static IOrderedQueryable<Tarefa> Ordenar<TChave>(IQueryable<Tarefa> consulta,
        Expression<Func<Tarefa, TChave>> chave, bool descendente) =>
        descendente ? consulta.OrderByDescending(chave) : consulta.OrderBy(chave);

    public Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default) =>
        db.Tarefas.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default)
    {
        nova.Id = 0;
        nova.CriadaEm = relogio.GetUtcNow();
        db.Tarefas.Add(nova);
        await db.SaveChangesAsync(ct);
        return nova;
    }

    public async Task<ResultadoAtualizacao> AtualizarAsync(int id, uint versaoLida, Action<Tarefa> aplicar,
        bool simularFalha = false, CancellationToken ct = default)
    {
        // Transação explícita: a alteração e a auditoria são confirmadas juntas, ou nenhuma delas.
        await using var transacao = await db.Database.BeginTransactionAsync(ct);

        var tarefa = await db.Tarefas.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tarefa is null)
            return ResultadoAtualizacao.NaoEncontrada;

        // A versão lida pelo cliente vira o valor original: o UPDATE só afeta a linha se o xmin ainda for esse.
        db.Entry(tarefa).Property(t => t.Versao).OriginalValue = versaoLida;
        var situacaoAnterior = tarefa.Situacao;
        aplicar(tarefa);

        db.EventosAuditoria.Add(new EventoAuditoria
        {
            TarefaId = tarefa.Id,
            Acao = "TarefaAtualizada",
            Detalhe = $"Situação: {situacaoAnterior} -> {tarefa.Situacao}",
            OcorridoEm = relogio.GetUtcNow()
        });

        try
        {
            await db.SaveChangesAsync(ct); // UPDATE com verificação de xmin + INSERT da auditoria
            if (simularFalha)
                throw new InvalidOperationException("Falha simulada depois de gravar: a transação será desfeita.");
            await transacao.CommitAsync(ct);
            logger.LogInformation("Tarefa {TarefaId} atualizada e auditada na mesma transação.", id);
            return ResultadoAtualizacao.Atualizada;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Estratégia explícita: rejeitar a gravação e pedir que o cliente leia de novo (não sobrescreve).
            await transacao.RollbackAsync(ct);
            logger.LogWarning("Conflito de concorrência na tarefa {TarefaId}: versão {VersaoLida} desatualizada.", id, versaoLida);
            return ResultadoAtualizacao.Conflito;
        }
        catch (InvalidOperationException) when (simularFalha)
        {
            await transacao.RollbackAsync(ct);
            logger.LogWarning("Transação da tarefa {TarefaId} desfeita (falha simulada).", id);
            throw;
        }
    }

    // R4: a auditoria é preservada (chave estrangeira com Restrict); por isso a exclusão é recusada
    // quando há histórico, e o contrato devolve 409 nesse caso.
    public async Task<ResultadoExclusao> ExcluirAsync(int id, CancellationToken ct = default)
    {
        if (!await db.Tarefas.AnyAsync(t => t.Id == id, ct))
            return ResultadoExclusao.NaoEncontrada;
        if (await db.EventosAuditoria.AnyAsync(e => e.TarefaId == id, ct))
            return ResultadoExclusao.PossuiHistorico;

        var removidas = await db.Tarefas.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        return removidas == 1 ? ResultadoExclusao.Excluida : ResultadoExclusao.NaoEncontrada;
    }

    public async Task<IReadOnlyList<EventoAuditoria>> ListarAuditoriaAsync(int tarefaId, CancellationToken ct = default) =>
        await db.EventosAuditoria.AsNoTracking()
            .Where(e => e.TarefaId == tarefaId)
            .OrderBy(e => e.Id)
            .ToListAsync(ct);
}
