using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.ViewModels;

/// <summary>
/// Dados digitados nos formulários de cadastro e edição. Separado do modelo de domínio
/// para que a view não exponha nem receba campos que não devem ser editados (Id, CriadaEm, Situacao).
/// </summary>
[PrazoCompativelComPrioridade]
public sealed class TarefaInputModel
{
    [Display(Name = "Título")]
    [Required(ErrorMessage = "Informe o título da tarefa.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O título deve ter entre {2} e {1} caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [Display(Name = "Descrição")]
    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string? Descricao { get; set; }

    [Display(Name = "Prioridade")]
    public PrioridadeTarefa Prioridade { get; set; } = PrioridadeTarefa.Media;

    [Display(Name = "Prazo")]
    [DataType(DataType.Date)]
    public DateTime? Prazo { get; set; }

    /// <summary>R3: versão lida ao abrir o formulário de edição (campo oculto), usada para detectar conflito.</summary>
    public uint Versao { get; set; }

    public static TarefaInputModel De(Tarefa t) => new()
    {
        Titulo = t.Titulo,
        Descricao = t.Descricao,
        Prioridade = t.Prioridade,
        Prazo = t.Prazo?.ToDateTime(TimeOnly.MinValue),
        Versao = t.Versao
    };

    public Tarefa ParaNovaTarefa() => AplicarEm(new Tarefa());

    public Tarefa AplicarEm(Tarefa t)
    {
        t.Titulo = Titulo.Trim();
        t.Descricao = string.IsNullOrWhiteSpace(Descricao) ? null : Descricao.Trim();
        t.Prioridade = Prioridade;
        t.Prazo = Prazo is { } p ? DateOnly.FromDateTime(p) : null;
        return t;
    }
}
