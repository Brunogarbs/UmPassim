import type { ReactNode } from "react";
import { Marca } from "./Marca";

/** Tela inteira para quando não há página: endereço errado ou falha inesperada. */
export function TelaDeAviso({ titulo, texto, children }: { titulo: string; texto: string; children: ReactNode }) {
  return (
    <main className="mx-auto flex w-full max-w-sm flex-1 flex-col justify-center gap-6 px-6 py-12">
      <span className="text-mata">
        <Marca />
      </span>
      <div>
        <h1 className="text-[1.9375rem] leading-[1.08] font-extrabold">{titulo}</h1>
        <p className="mt-2.5">{texto}</p>
      </div>
      <div className="flex flex-col gap-3">{children}</div>
    </main>
  );
}
