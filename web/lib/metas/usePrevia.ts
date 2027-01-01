"use client";

import { useEffect, useState } from "react";
import useSWR, { useSWRConfig } from "swr";
import { api } from "@/lib/api";
import type { ErroDaApi } from "@/lib/erros";
import type { Previas } from "@/lib/tipos";
import { planoDe, type MetaEmMontagem } from "./rascunho";

const ESPERA = 250;

const calcular = ([rota, corpo]: [string, string]) => api<Previas>(rota, "POST", JSON.parse(corpo));

/** As contas do plano, feitas pela Api enquanto a pessoa responde. */
export function usePrevia(metas: MetaEmMontagem[]) {
  const corpo = metas.length ? JSON.stringify({ metas: metas.map(planoDe) }) : null;
  const [assentado, setAssentado] = useState(corpo);
  const { mutate } = useSWRConfig();

  // Espera a pessoa parar de mexer, em vez de pedir a conta a cada tecla.
  useEffect(() => {
    const espera = setTimeout(() => setAssentado(corpo), ESPERA);
    return () => clearTimeout(espera);
  }, [corpo]);

  const { data, error, isLoading, mutate: tentarDeNovo } = useSWR<Previas, ErroDaApi>(assentado ? ["goals/preview", assentado] : null, calcular, {
    keepPreviousData: true,
    revalidateOnFocus: false,
    revalidateIfStale: false,
  });

  return {
    previas: data,
    erro: error,
    tentarDeNovo,
    /** A conta na tela ainda é a da resposta anterior. */
    atrasada: isLoading || assentado !== corpo,
    /** A conta das respostas de agora, sem esperar a pausa. */
    async conferir(): Promise<Previas> {
      if (data && !error && !isLoading && assentado === corpo) return data;
      const chave: [string, string] = ["goals/preview", corpo!];
      return (await mutate<Previas>(chave, calcular(chave), { revalidate: false }))!;
    },
  };
}
