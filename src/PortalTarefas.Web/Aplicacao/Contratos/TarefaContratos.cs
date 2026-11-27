using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao.Contratos;

// Contrato HTTP da API de tarefas (Roteiro 4). A entidade Tarefa nunca é exposta:
// cada operação tem o seu DTO de entrada ou de saída. As propriedades "required" dos DTOs de saída
// aparecem como obrigatórias no documento OpenAPI e, portanto, no cliente TypeScript gerado.

/// <summary>Item da listagem paginada: só os campos necessários para a lista.</summary>
public sealed record TarefaResumoDto
{
    public required int Id { get; init; }
    public required string Titulo { get; init; }
    public required SituacaoTarefa Situacao { get; init; }
    public required PrioridadeTarefa Prioridade { get; init; }
    public required DateOnly? Prazo { get; init; }

    [Description("Verdadeiro quando o prazo já passou e a tarefa não foi concluída.")]
    public required bool Vencida { get; init; }
}

/// <summary>Representação completa de uma tarefa, incluindo o token de concorrência.</summary>
public sealed record TarefaDetalhesDto
{
    public required int Id { get; init; }
    public required string Titulo { get; init; }
    public required string? Descricao { get; init; }
    public required SituacaoTarefa Situacao { get; init; }
    public required PrioridadeTarefa Prioridade { get; init; }
    public required DateOnly? Prazo { get; init; }
    public required DateTimeOffset CriadaEm { get; init; }

    [Description("Token de concorrência. Deve ser devolvido sem alteração no PUT.")]
    public required uint Versao { get; init; }

    [Description("R6: equipe dona da tarefa. Editar tarefa de outra equipe exige permissão específica.")]
    public required string Equipe { get; init; }

    [Description("Atalho para Situacao == Concluida (campo acrescentado sem quebrar clientes).")] public bool Concluida => Situacao == SituacaoTarefa.Concluida;

    public static TarefaDetalhesDto De(Tarefa t) => new()
    {
        Id = t.Id,
        Titulo = t.Titulo,
        Descricao = t.Descricao,
        Situacao = t.Situacao,
        Prioridade = t.Prioridade,
        Prazo = t.Prazo,
        CriadaEm = t.CriadaEm,
        Versao = t.Versao,
        Equipe = t.Equipe
    };
}

/// <summary>Página de resultados com os metadados de navegação.</summary>
public sealed record PaginaTarefasDto
{
    public required IReadOnlyList<TarefaResumoDto> Itens { get; init; }

    [Description("Número da página devolvida (começa em 1).")]
    public required int Pagina { get; init; }

    [Description("Quantidade máxima de itens por página.")]
    public required int Tamanho { get; init; }

    [Description("Total de tarefas que atendem aos filtros, em todas as páginas.")]
    public required int TotalItens { get; init; }

    [Description("Total de páginas para o tamanho informado (0 quando não há itens).")]
    public required int TotalPaginas { get; init; }
}

/// <summary>Corpo do POST. Situação inicial é sempre Pendente.</summary>
public sealed class CriarTarefaDto
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O título deve ter entre {2} e {1} caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string? Descricao { get; set; }

    public PrioridadeTarefa Prioridade { get; set; } = PrioridadeTarefa.Media;

    public DateOnly? Prazo { get; set; }
}

/// <summary>Corpo do PUT (substituição dos campos editáveis). A versão lida é obrigatória.</summary>
public sealed class AtualizarTarefaDto
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O título deve ter entre {2} e {1} caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string? Descricao { get; set; }

    // "required": o PUT substitui todos os campos editáveis; omitir um deles gera 400 (JSON incompleto),
    // em vez de gravar silenciosamente o valor padrão do enum.
    public required SituacaoTarefa Situacao { get; set; }

    public required PrioridadeTarefa Prioridade { get; set; }

    public DateOnly? Prazo { get; set; }

    [Required(ErrorMessage = "Informe a versão obtida na leitura da tarefa (token de concorrência).")]
    [Description("Valor de 'versao' recebido no GET. Se a tarefa mudou depois disso, a resposta é 409.")]
    public uint? Versao { get; set; }
}

/// <summary>Evento de auditoria exposto pela API.</summary>
public sealed record EventoAuditoriaDto
{
    public required long Id { get; init; }
    public required string Acao { get; init; }
    public required string? Detalhe { get; init; }
    public required DateTimeOffset OcorridoEm { get; init; }

    public static EventoAuditoriaDto De(EventoAuditoria e) => new()
    {
        Id = e.Id,
        Acao = e.Acao,
        Detalhe = e.Detalhe,
        OcorridoEm = e.OcorridoEm
    };
}
