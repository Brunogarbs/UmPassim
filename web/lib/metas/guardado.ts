import { RASCUNHO_VAZIO, type Rascunho } from "./rascunho";

// O rascunho tem valores e peso: fica só neste aparelho e some ao concluir ou ao sair da conta.
const CHAVE = "umpassim_rascunho";
const VERSAO = 1;

export function lerRascunho(usuarioId: string): Rascunho {
  try {
    const guardado = JSON.parse(localStorage.getItem(CHAVE) ?? "null");
    if (guardado?.versao === VERSAO && guardado.usuarioId === usuarioId) return guardado.rascunho;
    // De outra pessoa ou de uma versão antiga do app.
    if (guardado) apagarRascunho();
  } catch {
    // Navegador sem armazenamento ou conteúdo estragado: começa do zero.
  }
  return RASCUNHO_VAZIO;
}

export function guardarRascunho(usuarioId: string, rascunho: Rascunho) {
  try {
    localStorage.setItem(CHAVE, JSON.stringify({ versao: VERSAO, usuarioId, rascunho }));
  } catch {
    // Sem espaço ou navegação privada: a montagem segue, só não sobrevive a fechar a página.
  }
}

export function apagarRascunho() {
  try {
    localStorage.removeItem(CHAVE);
  } catch {
    // Nada guardado, nada a apagar.
  }
}
