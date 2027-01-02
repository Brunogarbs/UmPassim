"use client";

import { useState, type FormEvent } from "react";
import { mutate as atualizar } from "swr";
import { Aviso } from "@/components/Aviso";
import { Botao } from "@/components/Botao";
import { CampoDeNumero } from "@/components/metas/Pecas";
import { api, useApi } from "@/lib/api";
import { lerNumero, mascararInteiro, reais } from "@/lib/formato";
import { nomeDoMes } from "@/lib/semana/datas";
import type { Meta } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";

interface Mes {
  fechamento: string;
  /** Nulo quando a pessoa ainda não disse. */
  valor: number | null;
}

/** Quanto a pessoa guardou em cada mês que fechou. Dá para contar depois ou corrigir. */
export function MesAMes({ meta }: { meta: Meta }) {
  const { data, mutate } = useApi<Mes[]>(`goals/${meta.id}/months`);
  const [aberto, setAberto] = useState<string>();
  if (!data?.length) return null;
  return (
    <section>
      <h2 className="text-[1.3125rem] font-bold">Mês a mês</h2>
      <ul className="mt-1 divide-y-2 border-b-2">
        {data.map((mes) => {
          const nome = `${nomeDoMes(mes.fechamento)} de ${mes.fechamento.slice(0, 4)}`;
          return (
            <li key={mes.fechamento} className="py-2">
              {aberto === mes.fechamento ? (
                <Informar
                  meta={meta}
                  mes={mes}
                  nome={nome}
                  aoFechar={() => setAberto(undefined)}
                  aoSalvar={async () => {
                    await mutate();
                    void atualizar((chave) => typeof chave === "string" && /^((calendar|check-ins)\/|pace$)/.test(chave));
                  }}
                />
              ) : (
                <div className="flex items-center justify-between gap-4">
                  <span className="inline-block first-letter:uppercase">{nome}</span>
                  <button type="button" onClick={() => setAberto(mes.fechamento)} className="min-h-11 text-right font-semibold underline-offset-4 hover:underline" aria-label={`${nome}: ${mes.valor === null ? "contar quanto foi" : `${reais(mes.valor)}, corrigir`}`}>
                    {mes.valor === null ? <span className="text-destaque">Contar quanto foi</span> : reais(mes.valor)}
                  </button>
                </div>
              )}
            </li>
          );
        })}
      </ul>
    </section>
  );
}

function Informar({ meta, mes, nome, aoFechar, aoSalvar }: { meta: Meta; mes: Mes; nome: string; aoFechar: () => void; aoSalvar: () => Promise<void> }) {
  const [valor, setValor] = useState(mes.valor === null ? "" : mascararInteiro(String(Math.trunc(mes.valor))));
  const [falta, setFalta] = useState(false);
  const { carregando, erro, enviar } = useEnvio();

  async function salvar(e: FormEvent) {
    e.preventDefault();
    const quantidade = lerNumero(valor);
    if (quantidade === null) return setFalta(true);
    const ok = await enviar(async () => {
      await api(`goals/${meta.id}/entries/${mes.fechamento}`, "PUT", { quantidade });
      await aoSalvar();
      return true;
    });
    if (ok) aoFechar();
  }

  return (
    <form noValidate onSubmit={salvar} className="flex flex-col gap-4 py-2">
      <CampoDeNumero
        autoFocus
        rotulo={`Quanto ${meta.subcategoria === "QuitarDivida" ? "pagou" : "guardou"} em ${nome}?`}
        antes="R$"
        inputMode="numeric"
        value={valor}
        onChange={(e) => (setValor(mascararInteiro(e.target.value)), setFalta(false))}
        erro={falta ? "Preencha o valor. Se não deu, coloque zero." : undefined}
      />
      {erro && <Aviso tom="atencao">{erro.message}</Aviso>}
      <div className="flex items-center gap-4">
        <Botao type="submit" carregando={carregando} className="flex-1">
          Salvar
        </Botao>
        <Botao variant="link" size="sm" disabled={carregando} onClick={aoFechar}>
          Cancelar
        </Botao>
      </div>
    </form>
  );
}
