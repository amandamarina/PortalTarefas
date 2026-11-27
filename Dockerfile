# syntax=docker/dockerfile:1
# R8: imagem única da aplicação (API + SPA React integrada aos estáticos da API).
# Estágios: frontend (npm ci + build) -> build (.NET restore + publish) -> final (só o runtime ASP.NET).
# Imagens base com versão explícita; nenhum segredo entra na imagem (configuração por variáveis de ambiente).

ARG NODE_TAG=24-alpine
ARG SDK_TAG=10.0
ARG RUNTIME_TAG=10.0.15

# ---------- 1. Front-end ----------
FROM node:${NODE_TAG} AS frontend
WORKDIR /src/src/PortalTarefas.Frontend
COPY src/PortalTarefas.Frontend/package.json src/PortalTarefas.Frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/PortalTarefas.Frontend/ ./
# O vite.config.ts publica em ../PortalTarefas.Web/wwwroot/app (base /app/).
RUN npm run build

# ---------- 2. Build e publicação da API ----------
FROM mcr.microsoft.com/dotnet/sdk:${SDK_TAG} AS build
WORKDIR /src
RUN dotnet --version
COPY src/PortalTarefas.Web/PortalTarefas.Web.csproj src/PortalTarefas.Web/
RUN dotnet restore src/PortalTarefas.Web/PortalTarefas.Web.csproj
COPY src/PortalTarefas.Web/ src/PortalTarefas.Web/
COPY --from=frontend /src/src/PortalTarefas.Web/wwwroot/app src/PortalTarefas.Web/wwwroot/app
# A geração do documento OpenAPI no build é desligada aqui: o contrato é verificado no CI, não na imagem.
RUN dotnet publish src/PortalTarefas.Web/PortalTarefas.Web.csproj -c Release -o /app/publish --no-restore \
    -p:OpenApiGenerateDocuments=false

# ---------- 3. Imagem final ----------
FROM mcr.microsoft.com/dotnet/aspnet:${RUNTIME_TAG} AS final
ARG VERSAO=local
LABEL org.opencontainers.image.title="PortalTarefas" \
      org.opencontainers.image.revision="${VERSAO}"
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    App__Versao=${VERSAO}
EXPOSE 8080
# Usuário não privilegiado já existente nas imagens oficiais do .NET (APP_UID).
USER $APP_UID
# Health Check: a imagem aspnet não traz curl; o orquestrador consulta /health/live e /health/ready.
ENTRYPOINT ["dotnet", "PortalTarefas.Web.dll"]
