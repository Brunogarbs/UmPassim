"use client";

import { useState } from "react";
import { Botao } from "@/components/Botao";
import { Falta } from "@/components/metas/Pecas";
import { Titulo } from "@/components/Titulo";
import { AREAS, TODAS_AS_AREAS } from "@/lib/metas/catalogo";
import type { Area } from "@/lib/tipos";
import { cn } from "@/lib/utils";

export function Areas({ ano, escolhidas, aoMudar, aoSeguir }: { ano: string; escolhidas: Area[]; aoMudar: (areas: Area[]) => void; aoSeguir: () => void }) {
  const [tentou, setTentou] = useState(false);
  return (
    <form
      onSubmit={(e) => {
        e.preventDefault();
        if (escolhidas.length) aoSeguir();
        else setTentou(true);
      }}
      className="pergunta flex flex-1 flex-col gap-6"
      style={{ "--de": "40px" } as React.CSSProperties}
    >
      <Titulo titulo={`O que merece sua atenção em ${ano}?`}>Escolha as áreas que pedem mudança. Não precisa ser em todas.</Titulo>
      <div className="grid grid-cols-2 gap-2.5">
        {TODAS_AS_AREAS.map((area) => {
          const escolhida = escolhidas.includes(area);
          return (
            <button
              key={area}
              type="button"
              aria-pressed={escolhida}
              onClick={() => aoMudar(escolhida ? escolhidas.filter((a) => a !== area) : [...escolhidas, area])}
              className={cn(
                "relative flex min-h-22 items-end overflow-hidden rounded-2xl p-3.5 text-left text-[1.1875rem] leading-[1.1] font-bold transition-[background-color,color,scale] duration-200 active:scale-[0.96] motion-reduce:transition-none",
                escolhida ? "bg-pessego text-sombra" : "bg-white/12 text-white hover:bg-white/20",
              )}
            >
              {/* A bolinha pousa na área escolhida. */}
              <span aria-hidden className={cn("absolute top-3.5 right-3.5 size-4 rounded-full", escolhida ? "assentar bg-mata" : "border-2 border-input")} />
              {AREAS[area].nome}
            </button>
          );
        })}
      </div>
      <div className="mt-auto flex flex-col gap-2 pt-2">
        {tentou && !escolhidas.length && <Falta>Escolha pelo menos uma área para seguir.</Falta>}
        <Botao type="submit">Escolher minhas metas</Botao>
      </div>
    </form>
  );
}
