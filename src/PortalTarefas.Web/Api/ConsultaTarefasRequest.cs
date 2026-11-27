using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Api;

/// <summary>
/// Parâmetros de query do GET /api/tarefas, recebidos com [AsParameters].
/// Todos são opcionais; os valores padrão e os limites são aplicados em Validar/ParaConsulta,
/// e não por clamp silencioso: valor fora do limite gera 400 com a mensagem do campo.
/// </summary>
public sealed class ConsultaTarefasRequest
{
    public const int PaginaPadrao = 1;
    public const int TamanhoPadrao = 10;
    public const int TamanhoMaximo = 50;
    public const int BuscaMaxima = 100;

    [FromQuery(Name = "pagina")]
    [Description("Número da página, a partir de 1. Padrão: 1.")]
    public int? Pagina { get; set; }

    [FromQuery(Name = "tamanho")]
    [Description("Itens por página, de 1 a 50. Padrão: 10.")]
    public int? Tamanho { get; set; }

    [FromQuery(Name = "ordenarPor")]
    [Description("Campo de ordenação: id, titulo, prazo ou criadaEm. Padrão: id.")]
    public string? OrdenarPor { get; set; }

    [FromQuery(Name = "direcao")]
    [Description("asc ou desc. Padrão: asc.")]
    public string? Direcao { get; set; }

    [FromQuery(Name = "situacao")]
    [Description("Filtra pela situação da tarefa.")]
    public SituacaoTarefa? Situacao { get; set; }

    [FromQuery(Name = "prioridade")]
    [Description("Filtra pela prioridade da tarefa.")]
    public PrioridadeTarefa? Prioridade { get; set; }

    [FromQuery(Name = "busca")]
    [Description("Trecho do título (sem diferenciar maiúsculas), até 100 caracteres.")]
    public string? Busca { get; set; }

    /// <summary>Nomes aceitos em ordenarPor (comparação sem diferenciar maiúsculas).</summary>
    public static IReadOnlyDictionary<string, CampoOrdenacao> CamposPermitidos { get; } =
        new Dictionary<string, CampoOrdenacao>(StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = CampoOrdenacao.Id,
            ["titulo"] = CampoOrdenacao.Titulo,
            ["prazo"] = CampoOrdenacao.Prazo,
            ["criadaEm"] = CampoOrdenacao.CriadaEm
        };

    /// <summary>Devolve os erros por parâmetro (vazio quando a consulta é válida).</summary>
    public Dictionary<string, string[]> Validar()
    {
        var erros = new Dictionary<string, string[]>();
        if (Pagina is < 1)
            erros["pagina"] = ["A página deve ser maior ou igual a 1."];
        if (Tamanho is < 1 or > TamanhoMaximo)
            erros["tamanho"] = [$"O tamanho da página deve estar entre 1 e {TamanhoMaximo}."];
        if (OrdenarPor is not null && !CamposPermitidos.ContainsKey(OrdenarPor))
            erros["ordenarPor"] = [$"Campo de ordenação não permitido. Use: {string.Join(", ", CamposPermitidos.Keys)}."];
        if (Direcao is not null && !Direcao.Equals("asc", StringComparison.OrdinalIgnoreCase)
                                && !Direcao.Equals("desc", StringComparison.OrdinalIgnoreCase))
            erros["direcao"] = ["A direção deve ser asc ou desc."];
        if (Busca is { Length: > BuscaMaxima })
            erros["busca"] = [$"A busca deve ter no máximo {BuscaMaxima} caracteres."];
        return erros;
    }

    /// <summary>Converte para a consulta da camada de aplicação, com os padrões aplicados. Chamar só depois de Validar.</summary>
    public ConsultaTarefas ParaConsulta(DateOnly hoje) => new(
        Pagina ?? PaginaPadrao,
        Tamanho ?? TamanhoPadrao,
        OrdenarPor is null ? CampoOrdenacao.Id : CamposPermitidos[OrdenarPor],
        Descendente: string.Equals(Direcao, "desc", StringComparison.OrdinalIgnoreCase),
        Situacao,
        Prioridade,
        string.IsNullOrWhiteSpace(Busca) ? null : Busca.Trim(),
        hoje);
}
