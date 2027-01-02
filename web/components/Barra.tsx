"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useState, type ReactNode } from "react";
import { cn } from "@/lib/utils";

const ABAS: { rota: string; nome: string; icone: ReactNode }[] = [
  {
    rota: "/",
    nome: "Início",
    icone: (
      <>
        <path d="M4 9.5h16M8 3.5v3M16 3.5v3M6.5 5h11A2.5 2.5 0 0 1 20 7.5v10a2.5 2.5 0 0 1-2.5 2.5h-11A2.5 2.5 0 0 1 4 17.5v-10A2.5 2.5 0 0 1 6.5 5z" />
        <circle cx="12" cy="14.5" r="1.75" fill="currentColor" />
      </>
    ),
  },
  { rota: "/ritmo", nome: "Ritmo", icone: <path d="M2.5 18a3.2 6 0 0 1 6.4 0a3.2 12 0 0 1 6.4 0a3.2 6 0 0 1 6.2 0" /> },
  { rota: "/conta", nome: "Conta", icone: <path d="M12 11.5a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4.5 20.5c.6-3.700 3.5-5.700 7.5-5.700s6.900 2 7.5 5.700" /> },
];

/** As três partes do app, ao alcance do polegar. Encolhe ao descer a tela e volta ao subir. */
export function Barra() {
  const caminho = usePathname();
  const [pequena, setPequena] = useState(false);
  useEffect(() => {
    let antes = window.scrollY;
    const aoRolar = () => {
      const agora = window.scrollY;
      if (Math.abs(agora - antes) < 12) return;
      setPequena(agora > antes && agora > 60);
      antes = agora;
    };
    window.addEventListener("scroll", aoRolar, { passive: true });
    return () => window.removeEventListener("scroll", aoRolar);
  }, []);

  // A página de uma meta faz parte do início.
  const atual = Math.max(0, ABAS.findIndex(({ rota }) => rota !== "/" && caminho.startsWith(rota)));
  return (
    <nav aria-label="Principal" className="barra pointer-events-none fixed inset-x-0 bottom-[calc(0.875rem+env(safe-area-inset-bottom))] z-20 flex justify-center transition-[translate] duration-200 motion-reduce:transition-none">
      <ul className="sobre-mata pointer-events-auto relative flex rounded-full p-1.5 shadow-[0_10px_28px_rgb(23_51_43/0.32)]">
        <li
          aria-hidden
          className={cn("absolute inset-y-1.5 left-1.5 rounded-full bg-pessego transition-[translate,width] duration-300 ease-[cubic-bezier(0.3,1.3,0.5,1)] motion-reduce:transition-none", pequena ? "w-14" : "w-23")}
          style={{ translate: `${atual * 100}% 0` }}
        />
        {ABAS.map(({ rota, nome, icone }, i) => (
          <li key={rota}>
            <Link
              href={rota}
              aria-current={i === atual ? "page" : undefined}
              onClick={() => setPequena(false)}
              className={cn(
                "relative flex flex-col items-center justify-center rounded-full transition-[width,height,color] duration-300 motion-reduce:transition-none",
                pequena ? "h-11 w-14" : "h-14 w-23",
                i === atual && "text-sombra",
              )}
            >
              <svg aria-hidden key={String(i === atual)} viewBox="0 0 24 24" className={cn("size-6 shrink-0", i === atual && "pular")} fill="none" stroke="currentColor" strokeWidth="2.25" strokeLinecap="round" strokeLinejoin="round">
                {icone}
              </svg>
              <span className={cn("overflow-hidden text-[0.9375rem] leading-tight font-semibold transition-[height,opacity] duration-200 motion-reduce:transition-none", pequena ? "h-0 opacity-0" : "h-4.5")}>{nome}</span>
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
}
