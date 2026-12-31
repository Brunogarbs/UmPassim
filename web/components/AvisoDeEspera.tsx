"use client";

import { useEffect, useSyncExternalStore } from "react";
import { comEspera, estaDemorando, ouvirDemora } from "@/lib/espera";

/** Explica a demora quando o servidor precisa acordar. */
export function AvisoDeEspera() {
  const demorando = useSyncExternalStore(ouvirDemora, estaDemorando, () => false);
  return (
    <div role="status" className="pointer-events-none fixed inset-x-0 bottom-[calc(1rem+env(safe-area-inset-bottom))] z-50 flex justify-center px-4">
      {demorando && (
        <p className="max-w-sm rounded-lg bg-sombra px-4 py-3 text-base text-white">
          <strong className="font-semibold">Acordando o servidor…</strong> Quando ninguém usa por um tempo, ele descansa. Pode levar até 1 minuto.
        </p>
      )}
    </div>
  );
}

/** Nas telas de entrada, já vai acordando o servidor enquanto a pessoa digita. */
export function AcordarServidor() {
  useEffect(() => {
    comEspera(fetch("/api/health/live")).catch(() => {});
  }, []);
  return null;
}
