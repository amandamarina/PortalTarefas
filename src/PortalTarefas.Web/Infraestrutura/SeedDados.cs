using Microsoft.EntityFrameworkCore;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura;

/// <summary>
/// Seed idempotente: as tarefas de exemplo só são inseridas quando a tabela está vazia.
/// É chamado pelo EF depois de aplicar migrations (dotnet ef database update ou MigrateAsync),
/// inclusive quando não há migration pendente; por isso a verificação é obrigatória.
/// R5: a versão anterior verificava cada título e reinseria uma tarefa de exemplo depois que o
/// usuário a renomeava (duplicação observada no Roteiro 4). Verificar a tabela inteira evita isso.
/// </summary>
public static class SeedDados
{
    private static List<Tarefa> TarefasIniciais()
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var agora = DateTimeOffset.UtcNow; // o PostgreSQL (timestamptz) recebe sempre UTC
        return
        [
            new() { Titulo = "Configurar pipeline HTTP", Descricao = "Ordenar os middlewares e registrar os logs.", Situacao = SituacaoTarefa.Pendente, Prioridade = PrioridadeTarefa.Alta, Prazo = hoje.AddDays(3), CriadaEm = agora },
            new() { Titulo = "Revisar validações", Descricao = "Conferir mensagens em português.", Situacao = SituacaoTarefa.EmAndamento, Prioridade = PrioridadeTarefa.Media, Prazo = hoje.AddDays(7), CriadaEm = agora },
            new() { Titulo = "Atualizar dependências", Situacao = SituacaoTarefa.Pendente, Prioridade = PrioridadeTarefa.Media, Prazo = hoje.AddDays(-1), CriadaEm = agora },
            new() { Titulo = "Documentar decisões", Descricao = "Registrar a escolha entre Minimal APIs e MVC.", Situacao = SituacaoTarefa.Concluida, Prioridade = PrioridadeTarefa.Baixa, Prazo = hoje.AddDays(-2), CriadaEm = agora }
        ];
    }

    // Versão síncrona: usada pelas ferramentas (dotnet ef database update).
    public static void Aplicar(DbContext contexto)
    {
        var tarefas = contexto.Set<Tarefa>();
        if (tarefas.Any())
            return;
        tarefas.AddRange(TarefasIniciais());
        contexto.SaveChanges();
    }

    // Versão assíncrona: usada pela aplicação (MigrateAsync na inicialização).
    public static async Task AplicarAsync(DbContext contexto, CancellationToken ct)
    {
        var tarefas = contexto.Set<Tarefa>();
        if (await tarefas.AnyAsync(ct))
            return;
        tarefas.AddRange(TarefasIniciais());
        await contexto.SaveChangesAsync(ct);
    }
}
