using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao;

/// <summary>
/// Implementação em memória, registrada como singleton. O lock protege a lista contra
/// acessos simultâneos e as cópias evitam que quem chama altere o estado interno sem passar pelo serviço.
/// </summary>
public sealed class TarefaServiceMemoria : ITarefaService
{
    private readonly List<Tarefa> _tarefas = [];
    private readonly Lock _trava = new();
    private readonly TimeProvider _relogio;
    private int _proximoId = 1;

    public TarefaServiceMemoria(TimeProvider relogio)
    {
        _relogio = relogio;
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
        Adicionar(new Tarefa { Titulo = "Configurar pipeline HTTP", Descricao = "Ordenar os middlewares e registrar os logs.", Situacao = SituacaoTarefa.Pendente, Prioridade = PrioridadeTarefa.Alta, Prazo = hoje.AddDays(3) });
        Adicionar(new Tarefa { Titulo = "Revisar validações", Descricao = "Conferir mensagens em português.", Situacao = SituacaoTarefa.EmAndamento, Prioridade = PrioridadeTarefa.Media, Prazo = hoje.AddDays(7) });
        Adicionar(new Tarefa { Titulo = "Atualizar dependências", Situacao = SituacaoTarefa.Pendente, Prioridade = PrioridadeTarefa.Media, Prazo = hoje.AddDays(-1) });
        Adicionar(new Tarefa { Titulo = "Documentar decisões", Descricao = "Registrar a escolha entre Minimal APIs e MVC.", Situacao = SituacaoTarefa.Concluida, Prioridade = PrioridadeTarefa.Baixa, Prazo = hoje.AddDays(-2) });
    }

    public Task<IReadOnlyList<Tarefa>> ListarAsync(SituacaoTarefa? situacao, string? busca, CancellationToken ct = default)
    {
        lock (_trava)
        {
            IEnumerable<Tarefa> consulta = _tarefas;
            if (situacao is not null)
                consulta = consulta.Where(t => t.Situacao == situacao);
            if (!string.IsNullOrWhiteSpace(busca))
                consulta = consulta.Where(t => t.Titulo.Contains(busca, StringComparison.OrdinalIgnoreCase));
            IReadOnlyList<Tarefa> resultado = consulta.OrderBy(t => t.Id).Select(Copiar).ToList();
            return Task.FromResult(resultado);
        }
    }

    public Task<Tarefa?> ObterAsync(int id, CancellationToken ct = default)
    {
        lock (_trava)
        {
            var tarefa = _tarefas.FirstOrDefault(t => t.Id == id);
            return Task.FromResult(tarefa is null ? null : Copiar(tarefa));
        }
    }

    public Task<Tarefa> CriarAsync(Tarefa nova, CancellationToken ct = default)
    {
        lock (_trava)
        {
            return Task.FromResult(Copiar(Adicionar(Copiar(nova))));
        }
    }

    public Task<bool> AtualizarAsync(Tarefa tarefa, CancellationToken ct = default)
    {
        lock (_trava)
        {
            var indice = _tarefas.FindIndex(t => t.Id == tarefa.Id);
            if (indice < 0)
                return Task.FromResult(false);
            var atualizada = Copiar(tarefa);
            atualizada.CriadaEm = _tarefas[indice].CriadaEm; // data de criação não muda na edição
            _tarefas[indice] = atualizada;
            return Task.FromResult(true);
        }
    }

    // Chamado sempre dentro do lock (ou no construtor).
    private Tarefa Adicionar(Tarefa tarefa)
    {
        tarefa.Id = _proximoId++;
        tarefa.CriadaEm = _relogio.GetLocalNow();
        _tarefas.Add(tarefa);
        return tarefa;
    }

    private static Tarefa Copiar(Tarefa t) => new()
    {
        Id = t.Id,
        Titulo = t.Titulo,
        Descricao = t.Descricao,
        Situacao = t.Situacao,
        Prioridade = t.Prioridade,
        Prazo = t.Prazo,
        CriadaEm = t.CriadaEm
    };
}
