#!/usr/bin/env bash
# Roteiro 6: matriz de autorização (anônimo, usuário comum, usuário de outra equipe e administrador),
# login válido/inválido e rejeição do cookie depois do logout. Tudo é feito fora da SPA (curl),
# para provar que a autorização é do servidor.
#
# Segurança do próprio teste:
#  - as senhas são digitadas sem eco (read -s) e não aparecem na tela, no histórico nem nos argumentos;
#  - os cookies ficam em uma pasta temporária com permissão 700, apagada ao final;
#  - nenhum cabeçalho de resposta é impresso (Set-Cookie nunca aparece).
set -u
BASE="${BASE:-https://localhost:5001}"
CERT="${CERT:-$HOME/.local/share/portaltarefas/aspnet-dev.crt}"
TAREFA="${TAREFA:-2}"   # tarefa existente da equipe Plataforma
TMP="$(mktemp -d)"; chmod 700 "$TMP"; trap 'rm -rf "$TMP"' EXIT
FALHAS=0

read -rsp "Senha dos usuários comuns (ana e bruno): " SENHA_USUARIO; echo
read -rsp "Senha do administrador: " SENHA_ADMIN; echo

# req <jar|-> <método> <caminho> [corpo-json]  -> imprime só o status; o corpo fica em $TMP/corpo
req() {
  local jar="$1" metodo="$2" caminho="$3" corpo="${4:-}"
  local args=(curl -sS --cacert "$CERT" -X "$metodo" -o "$TMP/corpo" -w '%{http_code}')
  [ "$jar" != "-" ] && args+=(-b "$TMP/$jar" -c "$TMP/$jar")
  if [ -n "$corpo" ]; then
    printf '%s' "$corpo" | "${args[@]}" -H "Content-Type: application/json" --data-binary @- "$BASE$caminho"
  else
    "${args[@]}" "$BASE$caminho"
  fi
}

# entrar <jar> <email> <senha>  -> o JSON é montado com variáveis de ambiente (senha fora da linha de comando)
entrar() {
  local corpo; corpo=$(EMAIL="$2" SENHA="$3" python3 -c \
    'import json,os; print(json.dumps({"email": os.environ["EMAIL"], "senha": os.environ["SENHA"]}))')
  : > "$TMP/$1"
  req "$1" POST /api/auth/entrar "$corpo"
}

# Corpo do PUT montado a partir do GET atual (mantém os campos e envia a versão lida).
corpo_put() {
  req "$1" GET "/api/tarefas/$TAREFA" > /dev/null
  python3 -c 'import json,sys; t=json.load(open(sys.argv[1]));
print(json.dumps({k: t[k] for k in ("titulo","descricao","situacao","prioridade","prazo","versao")}))' "$TMP/corpo"
}

campo() { python3 -c 'import json,sys; print(json.load(open(sys.argv[1])).get(sys.argv[2], ""))' "$TMP/corpo" "$1"; }

linha() { printf '%-3s %-14s %-44s %-8s %-7s %s\n' "$@"; }
confere() { # <nº> <ator> <operação> <esperado> <obtido>
  local r="OK"; [ "$4" = "$5" ] || { r="FALHA"; FALHAS=$((FALHAS + 1)); }
  linha "$1" "$2" "$3" "$4" "$5" "$r"
}

linha "Nº" "Ator" "Operação" "Esperado" "Obtido" "Resultado"
linha "--" "--------------" "--------------------------------------------" "--------" "-------" "---------"

# ---------- Anônimo ----------
confere 01 anonimo "GET /api/tarefas (leitura pública)"            200 "$(req - GET /api/tarefas)"
confere 02 anonimo "GET /api/tarefas/$TAREFA/auditoria (privada)"   401 "$(req - GET /api/tarefas/$TAREFA/auditoria)"
confere 03 anonimo "POST /api/tarefas"                              401 "$(req - POST /api/tarefas '{"titulo":"Anonimo"}')"
confere 04 anonimo "PUT /api/tarefas/$TAREFA"                       401 "$(req - PUT /api/tarefas/$TAREFA '{}')"
confere 05 anonimo "DELETE /api/tarefas/$TAREFA"                    401 "$(req - DELETE /api/tarefas/$TAREFA)"
confere 06 anonimo "GET /api/auth/sessao"                           401 "$(req - GET /api/auth/sessao)"
confere 07 anonimo "POST /Tarefas/Create (formulário MVC)"          401 "$(req - POST /Tarefas/Create)"

# ---------- Login inválido: mesma resposta para senha errada e conta inexistente ----------
confere 08 anonimo "login: senha errada (ana)"                      401 "$(entrar x1 ana@portaltarefas.local 'Senha-Errada-123')"
MSG1="$(campo title) | $(campo detail)"
confere 09 anonimo "login: e-mail inexistente"                      401 "$(entrar x2 ninguem@portaltarefas.local 'Senha-Errada-123')"
MSG2="$(campo title) | $(campo detail)"
[ "$MSG1" = "$MSG2" ] && IGUAL=sim || IGUAL=nao
confere 10 anonimo "login: mensagens idênticas nos casos 08 e 09"   sim "$IGUAL"

# ---------- Usuário comum (ana, equipe Plataforma) ----------
confere 11 ana "login válido"                                       204 "$(entrar ana ana@portaltarefas.local "$SENHA_USUARIO")"
confere 12 ana "GET /api/auth/sessao"                               200 "$(req ana GET /api/auth/sessao)"
SESSAO_ANA="equipe=$(campo equipe) papeis=$(campo papeis)"
confere 13 ana "GET /api/tarefas/$TAREFA/auditoria"                 200 "$(req ana GET /api/tarefas/$TAREFA/auditoria)"
confere 14 ana "POST /api/tarefas"                                  201 "$(req ana POST /api/tarefas '{"titulo":"Criada no teste do R6","prioridade":"Baixa"}')"
NOVA="$(campo id)"
confere 15 ana "PUT /api/tarefas/$TAREFA (mesma equipe)"            200 "$(req ana PUT /api/tarefas/$TAREFA "$(corpo_put ana)")"
confere 16 ana "DELETE /api/tarefas/$NOVA (não é admin)"            403 "$(req ana DELETE /api/tarefas/$NOVA)"
confere 17 ana "GET /api/auth/eventos (não é admin)"                403 "$(req ana GET /api/auth/eventos)"

# ---------- Usuário comum de outra equipe (bruno, Suporte) ----------
confere 18 bruno "login válido"                                     204 "$(entrar bruno bruno@portaltarefas.local "$SENHA_USUARIO")"
confere 19 bruno "PUT /api/tarefas/$TAREFA (outra equipe)"          403 "$(req bruno PUT /api/tarefas/$TAREFA "$(corpo_put bruno)")"

# ---------- Administrador (equipe Gestao + claim tarefas:editar-outras-equipes) ----------
confere 20 admin "login válido"                                     204 "$(entrar admin admin@portaltarefas.local "$SENHA_ADMIN")"
confere 21 admin "PUT /api/tarefas/$TAREFA (claim de permissão)"    200 "$(req admin PUT /api/tarefas/$TAREFA "$(corpo_put admin)")"
confere 22 admin "DELETE /api/tarefas/$NOVA"                        204 "$(req admin DELETE /api/tarefas/$NOVA)"
confere 23 admin "GET /api/auth/eventos"                            200 "$(req admin GET /api/auth/eventos)"

# ---------- Logout: o cookie antigo (cópia feita antes do logout) deixa de valer ----------
cp "$TMP/ana" "$TMP/ana-copia"
confere 24 ana "POST /api/auth/sair"                                204 "$(req ana POST /api/auth/sair)"
confere 25 ana "GET /api/auth/sessao com o cookie copiado"          401 "$(req ana-copia GET /api/auth/sessao)"

unset SENHA_USUARIO SENHA_ADMIN
echo
echo "Sessão da ana no caso 12: $SESSAO_ANA"
echo "Tarefa criada no caso 14 e excluída no caso 22: $NOVA"
echo "Casos com falha: $FALHAS"
