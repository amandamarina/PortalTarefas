#!/usr/bin/env bash
# Roteiro 8: a mesma aplicação em "produção simulada" local, sem alterar o código.
# 1) sem a connection string -> deve falhar na inicialização com mensagem segura;
# 2) com a connection string vinda do User Secrets por variável de ambiente (valor nunca impresso) -> deve subir.
set -u
cd "$(dirname "$0")/../src/PortalTarefas.Web"
URL=http://localhost:5080

echo "=== 1. Produção sem ConnectionStrings__PortalTarefas ==="
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=$URL timeout 40 dotnet run --no-launch-profile --no-build \
  > /tmp/rot8-sem-conexao.log 2>&1
echo "código de saída: $?"
grep -m2 -E "OptionsValidationException|Configuração obrigatória" /tmp/rot8-sem-conexao.log | cut -c1-230
rm -f /tmp/rot8-sem-conexao.log

echo; echo "=== 2. Produção com a connection string em variável de ambiente ==="
CS="$(dotnet user-secrets list | sed -n 's/^ConnectionStrings:PortalTarefas = //p')"
[ -n "$CS" ] || { echo "connection string não encontrada no User Secrets"; exit 1; }
ConnectionStrings__PortalTarefas="$CS" ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=$URL \
  dotnet run --no-launch-profile --no-build > /tmp/rot8-prod.log 2>&1 &
PID=$!; unset CS
for i in $(seq 1 30); do curl -fsS $URL/health/live > /dev/null 2>&1 && break; sleep 1; done
echo "liveness : $(curl -sS $URL/health/live)"
echo "readiness: $(curl -sS $URL/health/ready)"
echo "api      : $(curl -sS -o /dev/null -w '%{http_code}' $URL/api/tarefas)"
echo "spa      : $(curl -sS -o /dev/null -w '%{http_code}' $URL/app/)"
echo "simulação (só Development): $(curl -sS -o /dev/null -w '%{http_code}' $URL/simulacao/calendario/saude)"
kill $PID; wait $PID 2>/dev/null
echo; echo "=== log da produção simulada (ambiente e avisos) ==="
grep -E "Hosting environment|warn:|fail:" /tmp/rot8-prod.log | cut -c1-200 | head -8
rm -f /tmp/rot8-prod.log
