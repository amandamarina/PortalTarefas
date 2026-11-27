#!/usr/bin/env bash
# Roteiro 7: health checks, correlação, output caching, retry/timeout/circuit breaker e rate limiting.
# Segurança: a senha da ana é digitada sem eco; cookies ficam em pasta temporária (700) apagada ao final;
# nenhum cabeçalho com cookie é impresso (só Age, Retry-After e X-Correlation-Id, que não são sensíveis).
set -u
BASE="${BASE:-https://localhost:5001}"
CERT="${CERT:-$HOME/.local/share/portaltarefas/aspnet-dev.crt}"
TAREFA="${TAREFA:-2}"
TMP="$(mktemp -d)"; chmod 700 "$TMP"; trap 'rm -rf "$TMP"' EXIT
C=(curl -sS --cacert "$CERT")

secao() { printf '\n=== %s ===\n' "$1"; }
# chama <método> <caminho> -> "status tempo(s)" ; corpo em $TMP/corpo ; cabeçalhos em $TMP/cab
chama() { "${C[@]}" -X "$1" -D "$TMP/cab" -o "$TMP/corpo" -w '%{http_code} %{time_total}s' "$BASE$2"; }
campo() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); print(d.get(sys.argv[2], ""))' "$TMP/corpo" "$1" 2>/dev/null; }
cab() { grep -i "^$1:" "$TMP/cab" | tr -d '\r' | sed 's/^[^:]*: //'; }
modo() { "${C[@]}" -X POST -o /dev/null -w '%{http_code}' "$BASE/simulacao/calendario/modo/$1"; }
calendario() { local r; r=$(chama GET /api/calendario/proximo-dia-util); printf '%-34s -> %s  %s\n' "$1" "$r" "$(campo title)$(campo proximoDiaUtil)"; }

read -rsp "Senha dos usuários comuns (ana): " SENHA; echo

secao "1. Health checks com tudo saudável"
modo normal > /dev/null
echo "liveness  -> $(chama GET /health/live)  $(cat "$TMP/corpo")"
echo "readiness -> $(chama GET /health/ready)  $(cat "$TMP/corpo")"

secao "2. Correlação (procure o id no log do servidor)"
"${C[@]}" -H "X-Correlation-Id: rot7-correlacao-001" -o /dev/null -w 'GET /api/tarefas/999 -> %{http_code}\n' "$BASE/api/tarefas/999"

secao "3. Output caching em GET /api/tarefas/$TAREFA (anônimo)"
echo "1ª leitura -> $(chama GET /api/tarefas/$TAREFA)  Age: $(cab Age)"
echo "2ª leitura -> $(chama GET /api/tarefas/$TAREFA)  Age: $(cab Age)"
# login da ana e PUT na tarefa (mesma equipe): deve invalidar a tag "tarefas"
CORPO=$(EMAIL=ana@portaltarefas.local SENHA="$SENHA" python3 -c \
  'import json,os; print(json.dumps({"email": os.environ["EMAIL"], "senha": os.environ["SENHA"]}))')
printf '%s' "$CORPO" | "${C[@]}" -c "$TMP/jar" -o /dev/null -w 'login ana -> %{http_code}\n' \
  -H "Content-Type: application/json" --data-binary @- "$BASE/api/auth/entrar"
unset CORPO SENHA
"${C[@]}" -b "$TMP/jar" -o "$TMP/t.json" "$BASE/api/tarefas/$TAREFA"
PUT=$(python3 -c 'import json,sys; t=json.load(open(sys.argv[1]));
print(json.dumps({k: t[k] for k in ("titulo","descricao","situacao","prioridade","prazo","versao")}))' "$TMP/t.json")
printf '%s' "$PUT" | "${C[@]}" -b "$TMP/jar" -X PUT -o /dev/null -w 'PUT pela ana (invalida o cache) -> %{http_code}\n' \
  -H "Content-Type: application/json" --data-binary @- "$BASE/api/tarefas/$TAREFA"
echo "3ª leitura -> $(chama GET /api/tarefas/$TAREFA)  Age: $(cab Age)  (sem Age = veio do banco)"
echo "4ª leitura -> $(chama GET /api/tarefas/$TAREFA)  Age: $(cab Age)"
echo "aguardando 31 s para a expiração..."; sleep 31
echo "5ª leitura -> $(chama GET /api/tarefas/$TAREFA)  Age: $(cab Age)  (expirou)"

secao "4. Métrica de negócio e span customizado (POST da ana)"
printf '%s' '{"titulo":"Criada no teste do R7","prioridade":"Alta"}' | "${C[@]}" -b "$TMP/jar" -o "$TMP/corpo" \
  -w 'POST /api/tarefas -> %{http_code}' -H "Content-Type: application/json" --data-binary @- "$BASE/api/tarefas"
echo "  (id $(campo id))"

secao "5. Resiliência da dependência (calendário simulado)"
modo normal > /dev/null;       calendario "normal"
modo intermitente > /dev/null; calendario "intermitente (retry recupera)"
echo "aguardando 11 s (janela do circuit breaker)..."; sleep 11
modo lento > /dev/null;        calendario "lento (timeout por tentativa)"
echo "aguardando 11 s (janela do circuit breaker)..."; sleep 11
modo falhando > /dev/null
calendario "falhando - chamada 1"
calendario "falhando - chamada 2"
calendario "falhando - chamada 3"
echo "liveness  -> $(chama GET /health/live)  $(cat "$TMP/corpo")"
echo "readiness -> $(chama GET /health/ready)  $(cat "$TMP/corpo")"
modo normal > /dev/null
calendario "normal, circuito ainda aberto"
echo "aguardando 11 s (fim da pausa do circuito)..."; sleep 11
calendario "normal após a pausa"
echo "readiness -> $(chama GET /health/ready)  $(cat "$TMP/corpo")"

secao "6. Rate limiting no painel: 30 requisições, 10 em paralelo"
seq 30 | xargs -P 10 -I{} "${C[@]}" -o /dev/null -w '%{http_code} %{time_total}\n' "$BASE/api/painel/ef" > "$TMP/carga"
sort "$TMP/carga" | awk '{n[$1]++; t[$1]+=$2} END {for (s in n) printf "status %s: %d respostas, tempo médio %.3f s\n", s, n[s], t[s]/n[s]}'
echo "exemplo de 429 -> $(chama GET /api/painel/ef)  Retry-After: $(cab Retry-After)  $(campo title)"
echo "Observação: carga local e curta; não indica capacidade de produção."
