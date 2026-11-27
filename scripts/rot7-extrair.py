#!/usr/bin/env python3
"""Roteiro 7: extrai do log do servidor as evidências de correlação, trace, métricas, resiliência e alerta.
Uso: python3 scripts/rot7-extrair.py evidencias/rot7-servidor.txt
Não imprime cabeçalhos nem corpos de requisição; só linhas de log e blocos do exportador de console."""
import re, sys
linhas = open(sys.argv[1], encoding="utf-8", errors="replace").read().splitlines()
eh_log = re.compile(r"^\d\d:\d\d:\d\d\.\d{3} ")

def secao(t): print(f"\n=== {t} ===")

# 1. Correlação: linhas do pedido com X-Correlation-Id fixo
secao("Correlação (X-Correlation-Id: rot7-correlacao-001)")
for l in [l for l in linhas if "rot7-correlacao-001" in l][:3]:
    m = re.search(r"TraceId:(\w+).*CorrelationId:(\S+) (.*)$", l)
    print(f"{l[:12]} TraceId={m.group(1)[:16]}… CorrelationId={m.group(2)} | {m.group(3)[:90]}" if m else l[:200])

# 2. Trace do POST /api/tarefas: TraceId do log e spans exportados com o mesmo TraceId
blocos, atual = [], None
for l in linhas:
    if l.startswith("Activity.TraceId:"):
        atual = [l]; blocos.append(atual)
    elif eh_log.match(l) or l.startswith("Metric Name:"):
        atual = None
    elif atual is not None:
        atual.append(l)
def campo(b, nome):
    for l in b:
        if l.startswith(nome): return l.split(":", 1)[1].strip()
    return ""
post = [l for l in linhas if "Requisição concluída: POST /api/tarefas -> 201" in l]
secao("Trace do POST /api/tarefas (log e spans com o mesmo TraceId)")
if post:
    trace = re.search(r"TraceId:(\w+)", post[-1]).group(1)
    print("log :", post[-1][:12], re.search(r"Requisição concluída.*$", post[-1]).group(0), f"TraceId={trace}")
    for b in blocos:
        if campo(b, "Activity.TraceId") == trace:
            tags = [l.strip() for l in b if l.startswith("    ") and ("tarefa." in l or "http.response.status_code" in l or "db.system" in l)]
            print(f"span: {campo(b,'Activity.DisplayName'):<32} kind={campo(b,'Activity.Kind'):<8} fonte={campo(b,'Activity.ActivitySourceName'):<36} "
                  f"duração={campo(b,'Activity.Duration')} {' '.join(tags)[:80]}")
else:
    print("nenhum POST 201 encontrado")

# 3. Métricas: último bloco exportado de cada métrica da aplicação
secao("Métricas da aplicação (último envio do exportador)")
for nome in ["portaltarefas.tarefas.criadas", "portaltarefas.requisicoes.rejeitadas", "portaltarefas.dependencia.duracao"]:
    ini = [i for i, l in enumerate(linhas) if l.startswith("Metric Name: " + nome)]
    if not ini: print(f"{nome}: não exportada"); continue
    i = ini[-1]; print(linhas[i][:150])
    for l in linhas[i + 1:i + 14]:
        if eh_log.match(l) or l.startswith("Metric Name:") or l.startswith("Activity."): break
        if l.strip(): print("   ", l.strip()[:150])

# 4. Resiliência, calendário, rate limiting e alerta
secao("Eventos de resiliência, dependência, rate limiting e alerta")
padroes = ["Resilience event occurred", "Calendário:", "Dependência simulada alterada", "ALERTA de capacidade",
           "/api/painel/ef -> 429", "/api/calendario/proximo-dia-util -> ", "Health check"]
for l in linhas:
    if eh_log.match(l) and any(p in l for p in padroes):
        msg = re.sub(r"=> .*?CorrelationId:\S+ ", "", l)          # remove escopos longos
        print(msg[:190])

# 5. Verificação de dados sensíveis no log
secao("Busca por dados sensíveis no log")
for termo in ["senha=", "password=", "__Host-", "Set-Cookie", "Authorization:"]:
    n = sum(1 for l in linhas if termo.lower() in l.lower())
    print(f"{termo:<15} {n} ocorrência(s)")
