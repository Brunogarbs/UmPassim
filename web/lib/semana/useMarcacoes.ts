"use client";

import { useCallback, useRef, useState } from "react";
import { useSWRConfig } from "swr";
import { api } from "@/lib/api";
import { mensagemDe } from "@/lib/erros";
import type { Calendario, Semana } from "@/lib/tipos";
import { chaveDaMarca, comSemana, type Marcas } from "./calendario";

/**
 * A marca aparece no toque e segue para a Api em fila, uma por vez: com toques rápidos no mesmo dia, só o último valor
 * é enviado, e uma resposta atrasada nunca passa por cima dele.
 */
export function useMarcacoes(rota: string) {
  const { mutate } = useSWRConfig();
  const [marcas, setMarcas] = useState<Marcas>({});
  const [falha, setFalha] = useState<string>();
  const fila = useRef(new Map<string, { rota: string; quantidade: number }>());
  const enviando = useRef(false);

  async function esvaziar() {
    if (enviando.current) return;
    enviando.current = true;
    for (let proxima = fila.current.entries().next(); !proxima.done; proxima = fila.current.entries().next()) {
      const [chave, { rota: doMes, quantidade }] = proxima.value;
      fila.current.delete(chave);
      const [metaId, dia] = chave.split("|");
      try {
        const semana = await api<Semana>(`goals/${metaId}/entries/${dia}`, "PUT", { quantidade });
        await mutate<Calendario>(doMes, (atual) => atual && comSemana(atual, semana, metaId, dia, quantidade), { revalidate: false });
      } catch (erro) {
        setFalha(mensagemDe(erro));
      }
      // A marca sai da frente só se a pessoa não tocou de novo enquanto esta ia.
      if (!fila.current.has(chave)) setMarcas((atuais) => Object.fromEntries(Object.entries(atuais).filter(([c]) => c !== chave)));
    }
    enviando.current = false;
    // Corrigir uma semana já fechada mexe no ritmo e na sequência.
    void mutate("pace");
  }

  function marcar(metaId: string, dia: string, quantidade: number) {
    const chave = chaveDaMarca(metaId, dia);
    setFalha(undefined);
    setMarcas((atuais) => ({ ...atuais, [chave]: quantidade }));
    fila.current.set(chave, { rota, quantidade });
    void esvaziar();
  }

  const esquecerFalha = useCallback(() => setFalha(undefined), []);
  return { marcas, falha, marcar, esquecerFalha };
}
