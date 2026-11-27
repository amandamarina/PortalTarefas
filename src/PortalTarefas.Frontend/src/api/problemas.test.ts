// R8: testes do front-end executados no CI com o executor nativo do Node (node --test).
// O Node remove as anotações de tipo do TypeScript ao executar; este arquivo fica fora do tsc (tsconfig.exclude).
import { test } from "node:test";
import assert from "node:assert/strict";
import { errosDoCampo } from "./problemas.ts";

const problema = {
  tipo: "problema",
  status: 400,
  titulo: "Dados inválidos.",
  erros: { Titulo: ["O título deve ter entre 3 e 120 caracteres."] },
};

test("encontra as mensagens do campo sem diferenciar maiúsculas", () => {
  assert.deepEqual(errosDoCampo(problema, "titulo"), ["O título deve ter entre 3 e 120 caracteres."]);
});

test("devolve lista vazia para campo sem erro", () => {
  assert.deepEqual(errosDoCampo(problema, "prazo"), []);
});

test("devolve lista vazia para falha de rede e para ausência de erro", () => {
  assert.deepEqual(errosDoCampo({ tipo: "rede", titulo: "Não foi possível conectar à API." }, "titulo"), []);
  assert.deepEqual(errosDoCampo(null, "titulo"), []);
});
