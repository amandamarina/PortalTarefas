// Roteiro 4: chamada real à API usando o cliente TypeScript gerado pelo NSwag.
// Executado pelo Node (remoção de tipos nativa), sem compilação e sem dependências.
// O certificado de desenvolvimento é aceito via NODE_EXTRA_CA_CERTS, sem mudança no sistema.
import { PortalTarefasClient } from "../src/PortalTarefas.Frontend/src/api/cliente.ts";

const base = process.env.BASE ?? "https://localhost:5001";
const cliente = new PortalTarefasClient(base, { fetch: (url, init) => fetch(url, init) });

console.log(`Node ${process.version} -> ${base}`);

const pagina = await cliente.listarTarefas(1, 2, "prazo", "asc", undefined, undefined, undefined);
console.log(`listarTarefas(pagina=1, tamanho=2, ordenarPor=prazo): ${pagina.itens.length} de ${pagina.totalItens} itens, ${pagina.totalPaginas} páginas`);
for (const t of pagina.itens)
  console.log(`  #${t.id} ${t.titulo} | ${t.situacao} | prazo ${t.prazo ?? "-"} | vencida=${t.vencida}`);

const detalhes = await cliente.obterTarefa(pagina.itens[0].id);
console.log(`obterTarefa(${detalhes.id}): versao=${detalhes.versao}, criadaEm=${detalhes.criadaEm}`);

try {
  await cliente.obterTarefa(999);
} catch (erro: any) {
  // Resposta documentada no contrato: o cliente lança o próprio Problem Details.
  console.log(`obterTarefa(999): status=${erro.status} title="${erro.title}"`);
}
