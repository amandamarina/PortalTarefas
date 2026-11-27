// Funções puras sobre erros da API, sem dependência do navegador nem do cliente gerado:
// podem ser testadas diretamente no Node (src/api/problemas.test.ts).
import type { ErroApi } from "./http";

/** Mensagens de um campo, sem diferenciar maiúsculas (a API usa "Titulo" e a tela usa "titulo"). */
export function errosDoCampo(erro: ErroApi | null, campo: string): string[] {
  if (erro?.tipo !== "problema" || !erro.erros) return [];
  const chave = Object.keys(erro.erros).find((k) => k.toLowerCase() === campo.toLowerCase());
  return chave ? erro.erros[chave] : [];
}
