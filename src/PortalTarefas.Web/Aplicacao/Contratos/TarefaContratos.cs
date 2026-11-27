using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>DTO de saída da tarefa. A versão é o token de concorrência que o cliente devolve na edição.</summary>
public sealed record TarefaDto(int Id, string Titulo, string? Descricao, SituacaoTarefa Situacao, uint Versao)
{
    public static TarefaDto De(Tarefa t) => new(t.Id, t.Titulo, t.Descricao, t.Situacao, t.Versao);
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

/// <summary>Corpo JSON da edição. A versão lida é obrigatória para detectar alterações concorrentes.</summary>
public sealed class AtualizarTarefaRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O título deve ter entre {2} e {1} caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string? Descricao { get; set; }

    public SituacaoTarefa Situacao { get; set; }

    [Required(ErrorMessage = "Informe a versão obtida na leitura da tarefa (token de concorrência).")]
    public uint? Versao { get; set; }
}

/// <summary>Evento de auditoria exposto pela API.</summary>
public sealed record EventoAuditoriaDto(long Id, string Acao, string? Detalhe, DateTimeOffset OcorridoEm)
{
    public static EventoAuditoriaDto De(EventoAuditoria e) => new(e.Id, e.Acao, e.Detalhe, e.OcorridoEm);
}
