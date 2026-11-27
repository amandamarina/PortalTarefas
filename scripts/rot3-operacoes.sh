#!/usr/bin/env bash
# Roteiro 3: transação com sucesso, rollback provocado, conflito de concorrência e painel EF x Dapper.
# Nenhuma credencial é enviada ou impressa.
set -u
BASE="${BASE:-https://localhost:5001}"
CERT="${CERT:-$HOME/.local/share/portaltarefas/aspnet-dev.crt}"
C=(curl -sS --cacert "$CERT")

caso() { printf '\n===== %s\n' "$1"; }
versao() { "${C[@]}" "$BASE/api/tarefas/$1" | grep -o '"versao":[0-9]*' | cut -d: -f2; }
put() { # put <id> <versao> <titulo> <situacao> [query]
  "${C[@]}" -X PUT "$BASE/api/tarefas/$1$5" -H "Content-Type: application/json" \
    -d "{\"titulo\":\"$3\",\"situacao\":\"$4\",\"versao\":$2}" -w '\nHTTP %{http_code}\n'
}

caso "01 Transação com sucesso: tarefa 2 concluída + auditoria"
V2=$(versao 2); echo "versão lida da tarefa 2: $V2"
put 2 "$V2" "Revisar validações" "Concluida" ""
"${C[@]}" "$BASE/api/tarefas/2/auditoria"; echo

caso "02 Rollback provocado: tarefa 3 com simularFalha=true"
V3=$(versao 3); echo "versão lida da tarefa 3: $V3"
put 3 "$V3" "Atualizar dependências (NÃO DEVE GRAVAR)" "Concluida" "?simularFalha=true"
echo "-- estado depois do rollback:"
"${C[@]}" "$BASE/api/tarefas/3"; echo
"${C[@]}" "$BASE/api/tarefas/3/auditoria"; echo

caso "03 Concorrência: duas sessões leem a tarefa 1 com a mesma versão"
V1=$(versao 1); echo "sessão A leu versão $V1; sessão B leu versão $V1"
echo "-- sessão A grava primeiro:"
put 1 "$V1" "Configurar pipeline HTTP (sessão A)" "EmAndamento" ""
echo "-- sessão B grava com a versão antiga:"
put 1 "$V1" "Configurar pipeline HTTP (sessão B)" "Concluida" ""
echo "-- estado final da tarefa 1:"
"${C[@]}" "$BASE/api/tarefas/1"; echo

caso "04 Painel: EF Core x Dapper"
echo -n "EF Core: "; "${C[@]}" "$BASE/api/painel/ef"; echo
echo -n "Dapper:  "; "${C[@]}" "$BASE/api/painel/dapper"; echo
