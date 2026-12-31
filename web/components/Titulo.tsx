import type { ReactNode } from "react";

/** Título da tela com uma linha de explicação, no tamanho das telas aprovadas. */
export function Titulo({ titulo, children }: { titulo: ReactNode; children?: ReactNode }) {
  return (
    <div>
      <h1 className="text-[1.9375rem] leading-[1.08] font-extrabold break-words">{titulo}</h1>
      {children && <p className="mt-2.5">{children}</p>}
    </div>
  );
}
