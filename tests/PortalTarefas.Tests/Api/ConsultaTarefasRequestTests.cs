using PortalTarefas.Web.Api;
using PortalTarefas.Web.Aplicacao.Contratos;

namespace PortalTarefas.Tests.Api;

/// <summary>R4: regras do contrato de listagem (limites de página e lista permitida de ordenação).</summary>
public class ConsultaTarefasRequestTests
{
    private static readonly DateOnly Hoje = new(2026, 11, 27);

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Tamanho_fora_do_limite_eh_rejeitado(int tamanho)
    {
        var erros = new ConsultaTarefasRequest { Tamanho = tamanho }.Validar();
        Assert.True(erros.ContainsKey("tamanho"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public void Tamanho_nos_limites_eh_aceito(int tamanho)
    {
        var requisicao = new ConsultaTarefasRequest { Tamanho = tamanho };
        Assert.Empty(requisicao.Validar());
        Assert.Equal(tamanho, requisicao.ParaConsulta(Hoje).Tamanho);
    }

    [Fact]
    public void Campo_de_ordenacao_fora_da_lista_eh_rejeitado()
    {
        var erros = new ConsultaTarefasRequest { OrdenarPor = "descricao; DROP TABLE" }.Validar();
        Assert.True(erros.ContainsKey("ordenarPor"));
    }

    [Theory]
    [InlineData("prazo", "desc", CampoOrdenacao.Prazo, true)]
    [InlineData("TITULO", "ASC", CampoOrdenacao.Titulo, false)]
    public void Campo_permitido_e_direcao_sao_convertidos(string campo, string direcao, CampoOrdenacao esperado, bool descendente)
    {
        var requisicao = new ConsultaTarefasRequest { OrdenarPor = campo, Direcao = direcao };
        Assert.Empty(requisicao.Validar());
        var consulta = requisicao.ParaConsulta(Hoje);
        Assert.Equal(esperado, consulta.OrdenarPor);
        Assert.Equal(descendente, consulta.Descendente);
    }

    [Fact]
    public void Sem_parametros_aplica_os_padroes()
    {
        var consulta = new ConsultaTarefasRequest().ParaConsulta(Hoje);
        Assert.Equal((1, 10, CampoOrdenacao.Id, false), (consulta.Pagina, consulta.Tamanho, consulta.OrdenarPor, consulta.Descendente));
    }
}
