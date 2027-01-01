"use client";

import useSWR, { type SWRConfiguration } from "swr";
import { comEspera } from "./espera";
import { apagarRascunho } from "./metas/guardado";
import { ErroDaApi, erroDaResposta, semConexao } from "./erros";

type Metodo = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

/** Faz o pedido e lê o corpo. Falha de rede vira mensagem em português; corpo que não é JSON (página de erro) é ignorado. */
async function chamar(endereco: string, opcoes: RequestInit) {
  let resposta: Response;
  let texto: string;
  try {
    resposta = await comEspera(fetch(endereco, opcoes));
    texto = await resposta.text();
  } catch {
    throw semConexao();
  }
  let json: unknown;
  try {
    json = texto ? JSON.parse(texto) : undefined;
  } catch {
    // Resposta boa que não dá para ler não pode passar por "sem dados".
    if (resposta.ok) throw erroDaResposta(502, undefined);
  }
  return { resposta, json };
}

/**
 * Chama a Api pelo proxy do próprio site (/api/...). Lança ErroDaApi em respostas de erro.
 * Em 401 (sessão ausente ou expirada) volta para o login guardando a página atual.
 */
export async function api<T = unknown>(caminho: string, metodo: Metodo = "GET", corpo?: unknown): Promise<T> {
  const temCorpo = corpo !== undefined;
  const { resposta, json } = await chamar(`/api/${caminho.replace(/^\//, "")}`, {
    method: metodo,
    headers: temCorpo ? { "content-type": "application/json" } : undefined,
    body: temCorpo ? JSON.stringify(corpo) : undefined,
  });

  if (resposta.status === 401 && !caminho.startsWith("auth/")) {
    irParaLogin();
    throw new ErroDaApi(401, "sessao_expirada", "Sua sessão expirou. Entre de novo.");
  }
  if (!resposta.ok) throw erroDaResposta(resposta.status, json);
  return json as T;
}

function irParaLogin() {
  const voltar = window.location.pathname + window.location.search;
  // Navegação completa de propósito: descarta o cache do SWR da sessão anterior.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign(`/entrar?voltar=${encodeURIComponent(voltar)}`);
}

/** Leitura com cache (SWR). Passe null para não buscar. */
export function useApi<T>(caminho: string | null, opcoes?: SWRConfiguration<T, ErroDaApi>) {
  return useSWR<T, ErroDaApi>(caminho, (c: string) => api<T>(c), opcoes);
}

export async function entrar(email: string, senha: string) {
  const { resposta, json } = await chamar("/api/sessao", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({ email, senha }),
  });
  if (!resposta.ok) throw erroDaResposta(resposta.status, json);
}

export async function sair() {
  apagarRascunho();
  await fetch("/api/sessao", { method: "DELETE" });
  // Navegação completa de propósito: descarta o cache do SWR da sessão encerrada.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign("/entrar");
}
