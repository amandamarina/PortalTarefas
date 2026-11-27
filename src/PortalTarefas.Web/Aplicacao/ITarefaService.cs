using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao;

/// <summary>Resultado de uma atualização com controle de concorrência.</summary>
public enum ResultadoAtualizacao
{
    Atualizada,
    NaoEncontrada,
    Conflito
}

/// <summary>Resultado da exclusão. Tarefa com histórico de auditoria não é excluída (regra do contrato).</summary>
public enum ResultadoExclusao
{
    Excluida,
    NaoEncontrada,
    PossuiHistorico
}

/// <summary>
/// Contrato do serviço de tarefas. É usado pelo controller MVC (R2) e pela API REST (R4);
/// a implementação com EF Core (R3) fica na camada de infraestrutura.
/// </summary>
public interface ITarefaService
{
    Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default);

    /// <summary>R4: filtros, ordenação e paginação executados no banco; devolve só a página pedida.</summary>
    Task<PaginaTarefasDto> ConsultarAsync(ConsultaTarefas consulta, CancellationToken ct = default);

    Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default);
    Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default);

    /// <summary>
    /// Aplica a alteração e registra a auditoria na mesma transação. A versão informada é a lida pelo
    /// cliente; se a linha mudou depois da leitura, o resultado é Conflito e nada é gravado.
    /// </summary>
    Task<ResultadoAtualizacao> AtualizarAsync(int id, uint versaoLida, Action<Tarefa> aplicar,
        bool simularFalha = false, CancellationToken ct = default);

    Task<ResultadoExclusao> ExcluirAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<EventoAuditoria>> ListarAuditoriaAsync(int tarefaId, CancellationToken ct = default);
}
