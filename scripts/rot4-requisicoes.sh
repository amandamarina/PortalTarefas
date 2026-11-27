#!/usr/bin/env bash
# Roteiro 4: casos obrigatórios do contrato REST (paginação, ordenação, filtros, Problem Details, Location).
# Nenhuma credencial é enviada ou impressa.
set -u
BASE="${BASE:-https://localhost:5001}"
CERT="${CERT:-$HOME/.local/share/portaltarefas/aspnet-dev.crt}"
C=(curl -sS --cacert "$CERT")
W='\nHTTP %{http_code} %header{location}\n'

caso() { printf '\n===== %s\n' "$1"; }
get() { echo "GET $1"; "${C[@]}" "$BASE$1" -w "$W"; }
json() { "${C[@]}" -X "$1" "$BASE$2" -H "Content-Type: application/json" -d "$3" -w "$W"; }
campo() { grep -o "\"$1\":[0-9]*" | head -n 1 | cut -d: -f2; }

caso "01 Padrões (pagina=1, tamanho=10, ordenarPor=id)"
get "/api/tarefas"

caso "02 Paginação: limite mínimo (tamanho=1) e máximo (tamanho=50)"
get "/api/tarefas?tamanho=1"
get "/api/tarefas?tamanho=50"

caso "03 Paginação fora dos limites: tamanho=0, tamanho=51 e pagina=0"
get "/api/tarefas?tamanho=0"
get "/api/tarefas?tamanho=51&pagina=0"

caso "04 Página vazia (pagina=99)"
get "/api/tarefas?pagina=99"

caso "05 Ordenação permitida (prazo desc) e campo não permitido (descricao)"
get "/api/tarefas?ordenarPor=prazo&direcao=desc"
get "/api/tarefas?ordenarPor=descricao"

caso "06 Filtros: um filtro e a combinação de dois"
get "/api/tarefas?situacao=Concluida"
get "/api/tarefas?situacao=Concluida&prioridade=Media"

caso "07 Valor de enum inválido na query (situacao=Arquivada)"
get "/api/tarefas?situacao=Arquivada"

caso "08 Criação: 201 com Location e 400 de validação"
CRIADA=$(json POST /api/tarefas '{"titulo":"Revisar contrato OpenAPI","prioridade":"Alta","prazo":"2026-12-05"}')
echo "$CRIADA"
ID=$(echo "$CRIADA" | campo id)
json POST /api/tarefas '{"titulo":"ab","prioridade":"Alta"}'

caso "09 Recurso inexistente (404) e identificador inválido (400)"
get "/api/tarefas/999"
get "/api/tarefas/0"

caso "10 Conflito de concorrência no PUT (409)"
V=$("${C[@]}" "$BASE/api/tarefas/$ID" | campo versao); echo "tarefa $ID lida com versao $V"
json PUT "/api/tarefas/$ID" "{\"titulo\":\"Revisar contrato OpenAPI\",\"situacao\":\"EmAndamento\",\"prioridade\":\"Alta\",\"prazo\":\"2026-12-05\",\"versao\":$V}"
json PUT "/api/tarefas/$ID" "{\"titulo\":\"Revisar contrato OpenAPI\",\"situacao\":\"Concluida\",\"prioridade\":\"Alta\",\"prazo\":\"2026-12-05\",\"versao\":$V}"

caso "11 Exclusão: 409 com histórico, 204 sem histórico e 404 depois"
"${C[@]}" -X DELETE "$BASE/api/tarefas/$ID" -w "$W"
TEMP=$(json POST /api/tarefas '{"titulo":"Tarefa temporária para exclusão"}' | campo id)
echo "DELETE /api/tarefas/$TEMP"; "${C[@]}" -X DELETE "$BASE/api/tarefas/$TEMP" -w "$W"
get "/api/tarefas/$TEMP"
