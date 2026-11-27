namespace PortalTarefas.Tests.Pipeline;

/// <summary>
/// R8: teste usado para demonstrar que uma falha de teste encerra o workflow antes da publicação.
/// Passa sempre, exceto quando o CI é disparado manualmente com a opção "falha_deliberada"
/// (variável PORTALTAREFAS_FALHA_DELIBERADA=1). Assim nenhum commit com teste quebrado vai para a main.
/// </summary>
public sealed class FalhaDeliberadaTests
{
    [Fact]
    public void Pipeline_sem_falha_deliberada()
    {
        if (Environment.GetEnvironmentVariable("PORTALTAREFAS_FALHA_DELIBERADA") == "1")
            Assert.Fail("Falha deliberada (workflow_dispatch) para demonstrar o bloqueio da publicação.");
    }
}
