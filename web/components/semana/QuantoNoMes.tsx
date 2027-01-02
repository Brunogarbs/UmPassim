"use client";

import { useEffect, useState } from "react";
import useSWR from "swr";
import { CampoDeNumero, Conta, Opcao } from "@/components/metas/Pecas";
import { api } from "@/lib/api";
import type { ErroDaApi } from "@/lib/erros";
import { lerNumero, mascararInteiro, reais } from "@/lib/formato";
import { contaDoMes } from "@/lib/semana/textos";
import type { ContaDoMes, DinheiroNoCheckIn } from "@/lib/tipos";

export interface RespostaDoMes {
  valor: number | null;
  /** A pessoa escolheu digitar. */
  outro: boolean;
}

const ESPERA = 250;

const calcular = ([rota, quantidade]: [string, number]) => api<ContaDoMes>(rota, "POST", { quantidade });

/** Quanto guardou no mês que fecha: normal, apertado, outro valor ou nada. */
export function QuantoNoMes({ meta, fechamento, resposta, falta, aoMudar }: { meta: DinheiroNoCheckIn; fechamento: string; resposta: RespostaDoMes; falta?: string; aoMudar: (resposta: RespostaDoMes) => void }) {
  const { valor, outro } = resposta;
  const [assentado, setAssentado] = useState(valor);
  useEffect(() => {
    const espera = setTimeout(() => setAssentado(valor), outro ? ESPERA : 0);
    return () => clearTimeout(espera);
  }, [valor, outro]);
  const { data: conta, isLoading } = useSWR<ContaDoMes, ErroDaApi>(assentado === null ? null : [`goals/${meta.id}/entries/${fechamento}/preview`, assentado], calcular, {
    keepPreviousData: true,
    revalidateOnFocus: false,
  });

  const opcao = (nome: string, quanto: number) => (
    <Opcao escolhida={!outro && valor === quanto} onClick={() => aoMudar({ valor: quanto, outro: false })}>
      {nome}
    </Opcao>
  );
  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap gap-2.5">
        {meta.normal > 0 && opcao(reais(meta.normal), meta.normal)}
        {meta.apertado > 0 && meta.apertado !== meta.normal && opcao(reais(meta.apertado), meta.apertado)}
        <Opcao escolhida={outro} onClick={() => aoMudar({ valor: null, outro: true })}>
          Outro valor
        </Opcao>
        {opcao("Não deu", 0)}
      </div>
      {outro && (
        <CampoDeNumero
          autoFocus
          rotulo="Valor em reais"
          rotuloEscondido
          antes="R$"
          inputMode="numeric"
          value={valor === null ? "" : mascararInteiro(String(Math.trunc(valor)))}
          onChange={(e) => aoMudar({ valor: lerNumero(mascararInteiro(e.target.value)), outro: true })}
          erro={falta}
        />
      )}
      {valor !== null && conta && <Conta atrasada={isLoading || assentado !== valor}>{contaDoMes(conta, meta.divida)}</Conta>}
    </div>
  );
}
