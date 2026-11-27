import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// R6: a SPA autenticada é publicada dentro da API (https://localhost:5001/app), na mesma origem do cookie.
// - base "/app/": caminhos dos arquivos gerados (ex.: /app/assets/index-xxxx.js);
// - outDir: wwwroot/app do projeto web, servido pelo UseStaticFiles e pelo MapFallbackToFile.
// O servidor de desenvolvimento (porta 5173) continua disponível, mas só para leitura anônima:
// em outra origem, sem credenciais no CORS, o cookie de sessão não é enviado.
export default defineConfig({
  base: "/app/",
  plugins: [react()],
  build: { outDir: "../PortalTarefas.Web/wwwroot/app", emptyOutDir: true },
  server: { port: 5173, strictPort: true },
  preview: { port: 5173, strictPort: true },
});
