using Microsoft.AspNetCore.Mvc.Rendering;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.ViewModels;

/// <summary>Dados mínimos para exibir uma tarefa na partial _ResumoTarefa.</summary>
public sealed record TarefaResumoViewModel(
    int Id, string Titulo, SituacaoTarefa Situacao, PrioridadeTarefa Prioridade, DateOnly? Prazo, bool Vencida)
{
    public static TarefaResumoViewModel De(Tarefa t, DateOnly hoje) =>
        new(t.Id, t.Titulo, t.Situacao, t.Prioridade, t.Prazo, t.EstaVencida(hoje));
}

/// <summary>Página de detalhes: reaproveita o resumo e acrescenta descrição e data de criação.</summary>
public sealed record TarefaDetalhesViewModel(TarefaResumoViewModel Resumo, string? Descricao, DateTimeOffset CriadaEm)
{
    public static TarefaDetalhesViewModel De(Tarefa t, DateOnly hoje) =>
        new(TarefaResumoViewModel.De(t, hoje), t.Descricao, t.CriadaEm.ToLocalTime()); // o banco devolve UTC
}

/// <summary>Página de lista: filtro aplicado e itens.</summary>
public sealed record ListaTarefasViewModel(SituacaoTarefa? Filtro, IReadOnlyList<TarefaResumoViewModel> Itens);

/// <summary>Rótulos em português para os enums do domínio, usados pelas views.</summary>
public static class RotulosDominio
{
    public static string Rotulo(this SituacaoTarefa s) => s switch
    {
        SituacaoTarefa.Pendente => "Pendente",
        SituacaoTarefa.EmAndamento => "Em andamento",
        SituacaoTarefa.Concluida => "Concluída",
        _ => s.ToString()
    };

    public static string Rotulo(this PrioridadeTarefa p) => p switch
    {
        PrioridadeTarefa.Baixa => "Baixa",
        PrioridadeTarefa.Media => "Média",
        PrioridadeTarefa.Alta => "Alta",
        _ => p.ToString()
    };

    public static IEnumerable<SelectListItem> OpcoesPrioridade() =>
        Enum.GetValues<PrioridadeTarefa>().Select(p => new SelectListItem(p.Rotulo(), p.ToString()));
}
