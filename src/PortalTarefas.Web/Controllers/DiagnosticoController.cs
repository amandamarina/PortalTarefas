using Microsoft.AspNetCore.Mvc;
using PortalTarefas.Web.Aplicacao.Contratos;

namespace PortalTarefas.Web.Controllers;

/// <summary>Versão MVC do endpoint de diagnóstico, equivalente à Minimal API.</summary>
[ApiController]
[Route("api/mvc/diagnostico")]
public sealed class DiagnosticoController(IHostEnvironment ambiente, TimeProvider relogio) : ControllerBase
{
    [HttpGet]
    public ActionResult<DiagnosticoInfo> Obter() =>
        Ok(DiagnosticoInfo.Criar("MVC (controller)", ambiente, relogio));
}
