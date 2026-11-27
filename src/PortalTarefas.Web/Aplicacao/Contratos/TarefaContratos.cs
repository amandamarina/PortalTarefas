using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>DTO de saída do Roteiro 1: identificador, título, descrição e situação.</summary>
public sealed record TarefaDto(int Id, string Titulo, string? Descricao, SituacaoTarefa Situacao)
{
    public static TarefaDto De(Tarefa t) => new(t.Id, t.Titulo, t.Descricao, t.Situacao);
}

/// <summary>Corpo JSON do cadastro. As anotações são verificadas pelo ValidacaoFiltro.</summary>
public sealed class NovaTarefaRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O título deve ter entre {2} e {1} caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string? Descricao { get; set; }

    public SituacaoTarefa Situacao { get; set; } = SituacaoTarefa.Pendente;
}
