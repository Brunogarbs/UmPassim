import type { ReactNode } from "react";

/** O que ainda falta para seguir. Acolhe: sem vermelho e sem "erro". */
export function Falta({ id, children }: { id?: string; children: ReactNode }) {
  return (
    <p id={id} role="alert" className="chegar mt-2 flex items-baseline gap-2.5 text-base font-semibold">
      <span aria-hidden className="size-2 shrink-0 rounded-full bg-pessego" />
      {children}
    </p>
  );
}
