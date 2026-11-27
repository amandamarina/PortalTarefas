#!/usr/bin/env bash
# Roteiro 1: executa as requisições de teste e mostra status, cabeçalhos relevantes e corpo.
# Nenhuma credencial é enviada ou impressa.
set -u
BASE="${BASE:-https://localhost:5001}"
CERT="${CERT:-$HOME/.local/share/portaltarefas/aspnet-dev.crt}"

caso() { printf '\n===== %s\n' "$1"; }

# Imprime a linha de status, só os cabeçalhos listados e o corpo da resposta.
req() {
  curl -sS -i --cacert "$CERT" "$@"; echo
} 
filtrar() {
  awk 'BEGIN{h=1}
       h && /^\r?$/ {h=0; next}
       h { sub(/\r$/,""); l=tolower($0)
           if ($0 ~ /^HTTP\// || l ~ /^(location|content-type|x-correlation-id|x-cliente-atendido|access-control-allow-origin|access-control-allow-methods|access-control-allow-headers|access-control-expose-headers):/) print
           next }
       { print }'
}

caso "01 Diagnóstico — Minimal API (HTTPS)";            req "$BASE/api/diagnostico" | filtrar
caso "02 Diagnóstico — controller MVC (HTTPS)";        req "$BASE/api/mvc/diagnostico" | filtrar
caso "03 HTTP redirecionado para HTTPS";               req "http://localhost:5000/api/diagnostico" | filtrar
caso "04 Rota válida: GET /api/tarefas/1";             req "$BASE/api/tarefas/1" | filtrar
caso "05 Rota válida, recurso inexistente: /999";      req "$BASE/api/tarefas/999" | filtrar
caso "06 Rota com valor inválido: id = 0";             req "$BASE/api/tarefas/0" | filtrar
caso "07 Rota com tipo inválido: id = abc";            req "$BASE/api/tarefas/abc" | filtrar
caso "08 Query string + cabeçalho X-Cliente-Id";       req "$BASE/api/tarefas?situacao=Pendente&busca=pipeline" -H "X-Cliente-Id: cli-portal-01" | filtrar
caso "09 Query string sem o cabeçalho opcional";       req "$BASE/api/tarefas?situacao=Pendente" | filtrar
caso "10 POST com corpo válido";                       req -X POST "$BASE/api/tarefas" -H "Content-Type: application/json" \
  -d '{"titulo":"Registrar evidências do Roteiro 1","descricao":"Executar o script de requisições","situacao":"EmAndamento"}' | filtrar
caso "11 POST com dados inválidos (título vazio)";     req -X POST "$BASE/api/tarefas" -H "Content-Type: application/json" \
  -d '{"titulo":"","descricao":"sem título"}' | filtrar
caso "12 POST com JSON malformado";                    req -X POST "$BASE/api/tarefas" -H "Content-Type: application/json" \
  -d '{"titulo": ' | filtrar
caso "13 Exceção controlada pelo middleware";          req "$BASE/api/diagnostico/falha" -H "X-Correlation-Id: rot1-teste-excecao" | filtrar
caso "14 CORS: preflight da origem autorizada";        req -X OPTIONS "$BASE/api/tarefas" -H "Origin: http://localhost:5173" \
  -H "Access-Control-Request-Method: POST" -H "Access-Control-Request-Headers: content-type" | filtrar
caso "15 CORS: preflight de origem não autorizada";    req -X OPTIONS "$BASE/api/tarefas" -H "Origin: http://origem-nao-autorizada.test" \
  -H "Access-Control-Request-Method: POST" -H "Access-Control-Request-Headers: content-type" | filtrar
caso "16 Arquivo estático (encerra o pipeline antes do roteamento)"; req "$BASE/sobre.txt" | filtrar
