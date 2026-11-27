using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Tests.Apoio;

/// <summary>Serviço falso em memória que conta as gravações feitas pelo controller.</summary>
public sealed class ServicoTarefasFalso : ITarefaService
{
    public List<Tarefa> Tarefas { get; } = [];
    public int Criacoes { get; private set; }

    public Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Tarefa>>(Tarefas.ToList());

    public Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Tarefas.FirstOrDefault(t => t.Id == id));

    public Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default)
    {
        Criacoes++;
        nova.Id = Tarefas.Count + 1;
        Tarefas.Add(nova);
        return Task.FromResult(nova);
    }

    public Task<ResultadoAtualizacao> AtualizarAsync(int id, uint versaoLida, Action<Tarefa> aplicar,
        bool simularFalha = false, CancellationToken ct = default)
    {
        var tarefa = Tarefas.FirstOrDefault(t => t.Id == id);
        if (tarefa is null)
            return Task.FromResult(ResultadoAtualizacao.NaoEncontrada);
        if (tarefa.Versao != versaoLida)
            return Task.FromResult(ResultadoAtualizacao.Conflito);
        aplicar(tarefa);
        tarefa.Versao++;
        return Task.FromResult(ResultadoAtualizacao.Atualizada);
    }

    public Task<IReadOnlyList<EventoAuditoria>> ListarAuditoriaAsync(int tarefaId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EventoAuditoria>>([]);
}

/// <summary>TempData sem armazenamento, só para o controller poder gravar mensagens no teste.</summary>
public sealed class ProvedorTempDataFalso : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
