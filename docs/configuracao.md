# Configuração do PortalTarefas (R8)

Valores comuns ficam em `appsettings.json`; diferenças por ambiente em `appsettings.Development.json` e
`appsettings.Production.json`. Segredos **nunca** ficam no repositório nem na imagem:

| Configuração | Variável de ambiente | Obrigatória | Onde fica o valor |
|---|---|---|---|
| Connection string do PostgreSQL | `ConnectionStrings__PortalTarefas` | sim | Development: User Secrets. Produção: secret store do provedor. CI: banco efêmero sem senha. |
| Ambiente | `ASPNETCORE_ENVIRONMENT` | sim | `Production` na imagem; `Development` no `launchSettings.json` |
| Porta HTTP do contêiner | `ASPNETCORE_HTTP_PORTS` | não (8080) | imagem |
| Aplicar migrations na inicialização | `Banco__AplicarMigracoes` | não (false fora de Development) | ambiente de teste |
| Endereço do serviço de calendário | `Dependencias__Calendario__Endereco` | não | configuração do ambiente |
| Origens CORS (front-end separado) | `Cors__OrigensPermitidas__0` | não | configuração do ambiente |
| Exportar telemetria no console | `Telemetria__ExportarConsole` | não | configuração do ambiente |
| Versão implantada (commit) | `App__Versao` | definida no build da imagem | Dockerfile (`--build-arg VERSAO`) |
| Senhas dos usuários de teste (R6) | `SeedUsuarios__SenhaUsuario`, `SeedUsuarios__SenhaAdmin` | só Development | User Secrets |

Sem a connection string, a aplicação **não inicia**: a validação de opções (`ValidateOnStart`) falha com uma
mensagem que cita apenas o nome da configuração. O arquivo `deploy/portaltarefas.env.exemplo` lista as variáveis sem valores.
