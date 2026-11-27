-- Roteiro 3: estado das tabelas (executado antes e depois das operações).
SELECT "Id", "Titulo", "Situacao", "Prazo", xmin AS versao FROM "Tarefas" ORDER BY "Id";
SELECT "Id", "TarefaId", "Acao", "Detalhe" FROM "EventosAuditoria" ORDER BY "Id";
SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";
