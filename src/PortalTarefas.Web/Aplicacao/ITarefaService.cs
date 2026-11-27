using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao;

/// <summary>Resultado de uma atualização com controle de concorrência.</summary>
public enum ResultadoAtualizacao
{
    Atualizada,
    NaoEncontrada,
    Conflito
}

/// <summary>
/// Contrato do serviço de tarefas. A implementação com EF Core (Roteiro 3) substituiu a
/// implementação em memória sem alterar os endpoints nem o controller MVC.
/// </summary>
public interface ITarefaService
{
    Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default);
    Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default);
    Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default);

    /// <summary>
    /// Aplica a alteração e registra a auditoria na mesma transação. A versão informada é a lida pelo
    /// cliente; se a linha mudou depois da leitura, o resultado é Conflito e nada é gravado.
    /// </summary>
    Task<ResultadoAtualizacao> AtualizarAsync(int id, uint versaoLida, Action<Tarefa> aplicar,
        bool simularFalha = false, CancellationToken ct = default);

    Task<IReadOnlyList<EventoAuditoria>> ListarAuditoriaAsync(int tarefaId, CancellationToken ct = default);
}
