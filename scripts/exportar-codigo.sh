#!/usr/bin/env bash
# Exporta os arquivos-fonte de um roteiro para evidencias/codigo-rotN.txt.
# Uso: scripts/exportar-codigo.sh <numero-do-roteiro> <arquivo-ou-pasta>...
set -euo pipefail
n="$1"; shift
saida="evidencias/codigo-rot${n}.txt"
{
  echo "# Código-fonte do Roteiro ${n} — commit $(git rev-parse --short HEAD 2>/dev/null || echo 'sem-commit')"
  for alvo in "$@"; do
    find "$alvo" -type f \( -name '*.cs' -o -name '*.cshtml' -o -name '*.json' -o -name '*.css' \
      -o -name '*.sh' -o -name '*.txt' -o -name '*.yml' -o -name '*.ts' -o -name '*.tsx' \) \
      -not -path '*/bin/*' -not -path '*/obj/*' -not -path '*/node_modules/*' | sort |
    while read -r f; do
      printf '\n===== %s =====\n' "$f"
      cat "$f"
    done
  done
} > "$saida"
echo "Gerado: $saida ($(wc -l < "$saida") linhas)"
