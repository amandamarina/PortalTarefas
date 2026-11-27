# Entrega e operação do PortalTarefas (R8)

## Integração do front-end: decisão
| Critério | Integrado (adotado) | Imagem/pipeline separado |
|---|---|---|
| Origem | SPA em `/app`, mesma origem da API | outra origem (CORS) |
| Cookie de sessão (R6) | funciona com `SameSite=Strict` e sem credenciais no CORS | exigiria CORS com credenciais ou JWT |
| Artefatos | 1 imagem, 1 versão | 2 imagens, versões a coordenar |
| Escala e cache de estáticos | junto com a API | independente (CDN) |
| Implantação | mais simples | front-end pode mudar sem rebuild da API |

Decisão: **integrado**, porque a autenticação por cookie depende da mesma origem e o projeto tem uma única equipe.

## Pipeline (`.github/workflows/ci.yml`)
1. `build-dotnet`: restore, build, testes (SDK do `global.json`) e verificação do contrato OpenAPI.
2. `build-frontend`: `npm ci`, `npm test`, `npm run build` (Node 24).
3. `publicar` (só se 1 e 2 passarem e fora de pull request): build da imagem com tag = commit, ambiente de teste
   efêmero (contêiner + PostgreSQL de serviço), smoke test e Health Check, push para o GHCR com `GITHUB_TOKEN`
   (token de curta duração, sem credencial longa) e inventário de dependências como artefato.

## Promoção e rollback
- Toda imagem é identificada pelo commit (`ghcr.io/<dono>/portaltarefas:<sha>`) e pelo label
  `org.opencontainers.image.revision`; `/health/live` devolve a mesma versão.
- **Promoção**: a mesma imagem (mesmo digest) aprovada no ambiente de teste é implantada em produção, sem novo build.
- **Rollback**: implantar novamente a tag do commit anterior registrado como estável e conferir `/health/ready`
  e a versão em `/health/live`. Migrations são aditivas; se uma migration não for compatível com a versão anterior,
  o rollback exige o script reverso gerado por `dotnet ef migrations script <atual> <anterior>`, aplicado antes.
- **Registro da versão implantada**: anotar data, ambiente, tag/digest e execução do CI em cada implantação.
