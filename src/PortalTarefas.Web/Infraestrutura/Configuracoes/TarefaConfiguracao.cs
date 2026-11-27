using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Infraestrutura.Configuracoes;

/// <summary>Mapeamento da tarefa pela Fluent API: chave, limites de texto, obrigatórios, índices e concorrência.</summary>
public sealed class TarefaConfiguracao : IEntityTypeConfiguration<Tarefa>
{
    public void Configure(EntityTypeBuilder<Tarefa> entidade)
    {
        entidade.ToTable("Tarefas");
        entidade.HasKey(t => t.Id);

        entidade.Property(t => t.Titulo).HasMaxLength(120).IsRequired();
        entidade.Property(t => t.Descricao).HasMaxLength(1000);

        // Enums gravados como texto: o banco fica legível e a consulta Dapper usa os mesmos valores.
        entidade.Property(t => t.Situacao).HasConversion<string>().HasMaxLength(20).IsRequired();
        entidade.Property(t => t.Prioridade).HasConversion<string>().HasMaxLength(10).IsRequired();
        entidade.Property(t => t.CriadaEm).IsRequired();

        // R6: equipe dona da tarefa. O valor padrão no banco preenche as linhas que já existiam.
        entidade.Property(t => t.Equipe).HasMaxLength(40).IsRequired().HasDefaultValue(Tarefa.EquipePadrao);

        // Token de concorrência (ponto dependente do provedor): no PostgreSQL, uint + IsRowVersion
        // é mapeado para a coluna de sistema xmin. No SQL Server, o equivalente seria rowversion.
        entidade.Property(t => t.Versao).IsRowVersion();

        entidade.HasIndex(t => t.Situacao).HasDatabaseName("IX_Tarefas_Situacao");
        // R3 (extensão): índice criado pela migration IndicePrazo.
        entidade.HasIndex(t => t.Prazo).HasDatabaseName("IX_Tarefas_Prazo");
    }
}
