using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Aplicacao;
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

    public async Task<IReadOnlyList<EventoAuditoria>> ListarAuditoriaAsync(int tarefaId, CancellationToken ct = default) =>
        await db.EventosAuditoria.AsNoTracking()
            .Where(e => e.TarefaId == tarefaId)
            .OrderBy(e => e.Id)
            .ToListAsync(ct);
}
