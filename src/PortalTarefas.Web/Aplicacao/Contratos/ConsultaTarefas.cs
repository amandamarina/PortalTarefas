using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>Campos aceitos em "ordenarPor" (lista permitida). Qualquer outro valor é rejeitado com 400.</summary>
public enum CampoOrdenacao
{
    Id,
    Titulo,
    Prazo,
    CriadaEm
}

/// <summary>
/// Consulta já validada e com os valores padrão aplicados. É o que a camada de aplicação recebe:
/// o serviço não conhece query string nem nomes de parâmetros HTTP.
/// </summary>
public sealed record ConsultaTarefas(
    int Pagina,
    int Tamanho,
    CampoOrdenacao OrdenarPor,
    bool Descendente,
    SituacaoTarefa? Situacao,
    PrioridadeTarefa? Prioridade,
    string? Busca,
    DateOnly Hoje);
