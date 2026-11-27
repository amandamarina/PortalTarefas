using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao;

/// <summary>
/// Contrato do serviço de tarefas. É assíncrono desde já para que a troca da
/// implementação em memória pela persistência com EF Core (Roteiro 3) não altere quem o consome.
/// </summary>
public interface ITarefaService
{
    Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default);
    Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default);
    Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default);
    Task<bool> AtualizarAsync(Tarefa tarefa, CancellationToken ct = default);
}
