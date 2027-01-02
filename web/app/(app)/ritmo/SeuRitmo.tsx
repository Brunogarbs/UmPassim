"use client";

import Link from "next/link";
import type { CSSProperties } from "react";
import { LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { Sequencia } from "@/components/ritmo/Sequencia";
import { Titulo } from "@/components/Titulo";
import { useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { andamento, convite, SITUACOES } from "@/lib/ritmo/textos";
import { nomeDoMes } from "@/lib/semana/datas";
import type { MetaNoRitmo, Ritmo, SituacaoDoRitmo } from "@/lib/tipos";
import { cn } from "@/lib/utils";

export function SeuRitmo() {
  const { data, error, mutate } = useApi<Ritmo>("pace");
  const erro = erroQueImpede(error, data);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!data) return <Carregando linhas={3} />;

  const rever = data.metas.filter((m) => m.pedeRevisao);
  return (
    <div className="flex flex-col gap-7">
      <LinkDeTexto href="/" className="-my-3 self-start">
        Voltar
      </LinkDeTexto>
      <Titulo titulo="Seu ritmo">{convite(rever.length) || "Cada meta, desde o começo do plano de hoje."}</Titulo>
      <Sequencia ritmo={data} />
      {data.metas.length > 0 ? (
        <ul className="divide-y-2 border-y-2">
          {data.metas.map((meta, i) => (
            <Linha key={meta.id} meta={meta} hoje={data.hoje} ordem={i} />
          ))}
        </ul>
      ) : (
        <p>Nenhuma meta em andamento agora.</p>
      )}
      {rever[0] && <LinkBotao href={`/metas/${rever[0].id}/replanejar`}>Rever {rever[0].titulo}</LinkBotao>}
    </div>
  );
}

const CORES: Record<SituacaoDoRitmo, string> = {
  Comecando: "border-input bg-white",
  NoRitmo: "border-mata bg-mata text-white",
  Atencao: "border-salvia bg-salvia",
  Rever: "border-pessego bg-pessego",
};

function Linha({ meta, hoje, ordem }: { meta: MetaNoRitmo; hoje: string; ordem: number }) {
  const { situacao, indice } = meta;
  const pedida = meta.pedeRevisao ? "Rever" : situacao;
  return (
    <li className="flex flex-col gap-2.5 py-4">
      <div className="flex items-start justify-between gap-3">
        <h2 className="min-w-0 text-[1.1875rem] leading-tight font-bold break-words">
          <Link href={`/metas/${meta.id}`} className="inline-flex min-h-11 min-w-11 items-center hover:underline">
            {meta.titulo}
          </Link>
        </h2>
        {pedida && <span className={cn("mt-1 shrink-0 rounded-full border-2 px-3.5 py-1 font-semibold", CORES[pedida])}>{SITUACOES[pedida]}</span>}
      </div>
      {indice !== null && !meta.alcancada && <Barra indice={indice} atraso={ordem * 90} />}
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0 text-muted-foreground">
          {andamento(meta, hoje).map((linha) => (
            <p key={linha}>{linha}</p>
          ))}
        </div>
        {meta.pedeRevisao && (
          <LinkDeTexto href={`/metas/${meta.id}/replanejar`} aria-label={`Rever ${meta.titulo}`} className="min-w-11 shrink-0 justify-end">
            Rever
          </LinkDeTexto>
        )}
      </div>
      {meta.mesSemValor && (
        <LinkDeTexto href={`/metas/${meta.id}`} className="-my-1.5 self-start">
          Contar quanto {meta.divida ? "pagou" : "guardou"} em {nomeDoMes(meta.mesSemValor)}
        </LinkDeTexto>
      )}
    </li>
  );
}

/** A bolinha corre até onde a pessoa chegou. */
function Barra({ indice, atraso }: { indice: number; atraso: number }) {
  return (
    <div aria-hidden className="relative mr-3.5 h-2 rounded-full bg-salvia">
      <div className="andar relative h-full rounded-full bg-mata" style={{ width: `${Math.min(1, indice) * 100}%`, animationDelay: `${atraso}ms` } as CSSProperties}>
        <span className="absolute top-1/2 right-0 size-3.5 translate-x-full -translate-y-1/2 rounded-full bg-pessego" />
      </div>
    </div>
  );
}
