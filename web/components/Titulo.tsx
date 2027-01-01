import type { ReactNode } from "react";

/** "e-mail" não pode quebrar no hífen. */
export function Email() {
  return <span className="whitespace-nowrap">e-mail</span>;
}

/** Título da tela com uma linha de explicação, no tamanho das telas aprovadas. */
export function Titulo({ titulo, children }: { titulo: ReactNode; children?: ReactNode }) {
  return (
    <div>
      <h1 className="text-[1.9375rem] leading-[1.08] font-extrabold text-balance break-words">{titulo}</h1>
      {children && <p className="mt-2.5">{children}</p>}
    </div>
  );
}
