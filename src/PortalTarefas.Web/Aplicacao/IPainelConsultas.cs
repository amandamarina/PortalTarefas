using PortalTarefas.Web.Aplicacao.Contratos;

namespace PortalTarefas.Web.Aplicacao;

/// <summary>A mesma leitura do painel em duas implementações, para comparação.</summary>
public interface IPainelConsultas
{
    Task<PainelDto> ObterComEfCoreAsync(DateOnly hoje, CancellationToken ct = default);
    Task<PainelDto> ObterComDapperAsync(DateOnly hoje, CancellationToken ct = default);
}
