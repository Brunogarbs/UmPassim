"use client";

import { useEffect, useState, type ReactNode } from "react";
import { pulosDasSemanas, Trilha } from "@/components/Trilha";
import { sequencia } from "@/lib/ritmo/textos";
import { PULOS } from "@/lib/semana/textos";
import type { Ritmo } from "@/lib/tipos";

/** A trilha das últimas semanas, com a bolinha percorrendo os pulos ao abrir. */
export function Sequencia({ ritmo, children }: { ritmo: Ritmo; children?: ReactNode }) {
  const { pulos } = ritmo;
  const [posicao, setPosicao] = useState(0);
  useEffect(() => {
    const partida = setTimeout(() => setPosicao(pulos.length), 250);
    return () => clearTimeout(partida);
  }, [pulos.length]);

  const { titulo, texto } = sequencia(ritmo);
  return (
    <section aria-label="Sequência de semanas" className="sobre-mata flex flex-col gap-4 rounded-3xl p-6">
      {pulos.length > 0 && (
        <Trilha pulos={pulosDasSemanas(pulos)} posicao={posicao} festa={false} rotulo={`Últimas semanas: ${pulos.map((p) => PULOS[p].replace("Semana ", "")).join(", ")}`} className="max-h-32" />
      )}
      <div>
        <h2 className="text-[1.625rem] leading-tight font-extrabold">{titulo}</h2>
        <p className="mt-1">{texto}</p>
      </div>
      {children}
    </section>
  );
}
