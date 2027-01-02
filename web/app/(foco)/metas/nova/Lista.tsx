"use client";

import { useState, type CSSProperties } from "react";
import { Botao } from "@/components/Botao";
import { PAPEL } from "@/components/Campo";
import { Falta, Traco } from "@/components/metas/Pecas";
import { Titulo } from "@/components/Titulo";
import { AREAS, TODAS_AS_AREAS } from "@/lib/metas/catalogo";
import { novaMeta, type Rascunho } from "@/lib/metas/rascunho";
import type { Area } from "@/lib/tipos";
import { cn } from "@/lib/utils";
import { novoId } from "@/lib/uuid";

const TAMANHO = 80;

interface Props {
  rascunho: Rascunho;
  vagas: number;
  maximo: number;
  prazo: string;
  aoMudar: (dados: Partial<Rascunho>) => void;
  aoVoltar: () => void;
  aoSeguir: (final: Pick<Rascunho, "metas" | "radar">) => void;
}

export function Lista({ rascunho, vagas, maximo, prazo, aoMudar, aoVoltar, aoSeguir }: Props) {
  const { metas, radar } = rascunho;
  // O que foi digitado em cada área e ainda não entrou na lista.
  const [novas, setNovas] = useState<Partial<Record<Area, string>>>({});
  const [tentou, setTentou] = useState(false);

  const areas = TODAS_AS_AREAS.filter((a) => rascunho.areas.includes(a) || metas.some((m) => m.area === a));
  const cheia = metas.length >= vagas;

  /** Sem vaga, a meta vai para o Radar. */
  function incluirEm(atual: Pick<Rascunho, "metas" | "radar">, area: Area) {
    const titulo = novas[area]?.trim();
    if (!titulo) return atual;
    return atual.metas.length < vagas
      ? { ...atual, metas: [...atual.metas, novaMeta(area, titulo, prazo)] }
      : { ...atual, radar: [...atual.radar, { id: novoId(), area, titulo }] };
  }

  function incluir(area: Area) {
    aoMudar(incluirEm({ metas, radar }, area));
    setNovas({ ...novas, [area]: "" });
  }

  function seguir() {
    // Quem escreveu e não tocou em "Incluir" também quer a meta.
    const final = areas.reduce(incluirEm, { metas, radar });
    setNovas({});
    if (final.metas.length || final.radar.length) aoSeguir(final);
    else setTentou(true);
  }

  const ativas = maximo - vagas;
  const contagem =
    vagas === 0 ? "Você já tem 5 em andamento, o máximo por vez. As novas vão para o Radar." : cheia ? `Cabem ${maximo} por vez. As próximas vão para o Radar.` : ativas ? `Cabem mais ${vagas}.` : `Cabem até ${maximo}.`;
  return (
    <div className="pergunta flex flex-1 flex-col gap-7" style={{ "--de": "40px" } as CSSProperties}>
      <Titulo titulo="Quais são suas metas em cada área?">
        Escreva do seu jeito. A gente ajusta depois. <strong className="font-semibold">{contagem}</strong>
      </Titulo>
      {areas.map((area) => (
        <section key={area} className="flex flex-col gap-1">
          <h2 className="text-[1.3125rem] leading-tight font-bold">{AREAS[area].nome}</h2>
          <ul>
            {metas
              .filter((m) => m.area === area)
              .map((m) => (
                <li key={m.id} className="chegar flex min-h-13 items-center gap-3 border-b-2">
                  <span aria-hidden className="size-2.5 shrink-0 rounded-full bg-pessego" />
                  <span className="min-w-0 flex-1 py-2 text-[1.1875rem] leading-snug font-semibold break-words">{m.titulo}</span>
                  <Tirar titulo={m.titulo} onClick={() => aoMudar({ metas: metas.filter((x) => x.id !== m.id) })} />
                </li>
              ))}
          </ul>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              incluir(area);
            }}
            className={cn(PAPEL, "mt-2 flex items-center gap-2 pr-1.5")}
          >
            <input
              type="text"
              aria-label={`Nova meta em ${AREAS[area].nome}`}
              placeholder={`Ex.: ${AREAS[area].exemplo}`}
              maxLength={TAMANHO}
              enterKeyHint="done"
              autoComplete="off"
              value={novas[area] ?? ""}
              onChange={(e) => setNovas({ ...novas, [area]: e.target.value })}
              className="h-15 min-w-0 flex-1 bg-transparent pl-4.5 text-[1.1875rem] font-semibold caret-mata outline-none placeholder:font-normal placeholder:text-muted-foreground"
            />
            {novas[area]?.trim() ? (
              <button type="submit" className="chegar min-h-12 rounded-[0.875rem] bg-pessego px-4 font-bold text-sombra">
                {cheia ? "Pôr no Radar" : "Incluir"}
              </button>
            ) : null}
          </form>
        </section>
      ))}
      {radar.length > 0 && (
        <section className="rounded-2xl bg-salvia p-4 text-sombra">
          <h2 className="text-[1.1875rem] font-bold">No Radar</h2>
          <ul className="mt-1">
            {radar.map((m) => (
              <li key={m.id} className="chegar flex min-h-11 flex-wrap items-center gap-x-3">
                <span className="min-w-0 flex-1 font-semibold break-words">{m.titulo}</span>
                {!cheia && (
                  <button
                    type="button"
                    className="min-h-11 font-semibold underline underline-offset-4"
                    onClick={() => aoMudar({ metas: [...metas, novaMeta(m.area, m.titulo, prazo, m.id)], radar: radar.filter((x) => x.id !== m.id) })}
                  >
                    Trazer para agora
                  </button>
                )}
                <Tirar titulo={m.titulo} onClick={() => aoMudar({ radar: radar.filter((x) => x.id !== m.id) })} />
              </li>
            ))}
          </ul>
          <p className="mt-1.5">{maximo} metas por vez. Estas ficam guardadas para quando abrir uma vaga.</p>
        </section>
      )}
      <div className="mt-auto flex flex-col gap-3 pt-2">
        {tentou && !metas.length && !radar.length && <Falta>Escreva pelo menos uma meta para seguir.</Falta>}
        <Botao onClick={seguir}>Montar meu plano</Botao>
        <Botao variant="link" size="sm" className="self-center" onClick={aoVoltar}>
          Voltar
        </Botao>
      </div>
    </div>
  );
}

function Tirar({ titulo, onClick }: { titulo: string; onClick: () => void }) {
  return (
    <button type="button" aria-label={`Tirar ${titulo}`} onClick={onClick} className="-mr-3 flex size-11 shrink-0 items-center justify-center rounded-full hover:bg-white/10">
      <Traco d="M5 5L15 15M15 5L5 15" />
    </button>
  );
}
