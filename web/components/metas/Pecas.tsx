"use client";

import { useId, type ComponentProps, type ReactNode } from "react";
import { cn } from "@/lib/utils";

/** Resposta de tocar. Escolhida, fica pêssego e ganha a bolinha da marca. */
export function Opcao({ escolhida, className, children, ...props }: ComponentProps<"button"> & { escolhida: boolean }) {
  return (
    <button
      type="button"
      aria-pressed={escolhida}
      {...props}
      className={cn(
        "flex min-h-13 items-center rounded-full border-2 px-5 py-2 text-left text-[1.125rem] leading-tight font-semibold transition-[background-color,border-color,color,scale] duration-150 active:scale-[0.97] motion-reduce:transition-none",
        escolhida ? "border-pessego bg-pessego text-sombra" : "border-input bg-transparent hover:bg-white/10",
        className,
      )}
    >
      {children}
    </button>
  );
}

/** Campo de número em tamanho de resposta, com R$, % ou a unidade ao lado. */
export function CampoDeNumero({
  rotulo,
  rotuloEscondido = false,
  antes,
  depois,
  erro,
  className,
  ...props
}: Omit<ComponentProps<"input">, "id"> & { rotulo: string; rotuloEscondido?: boolean; antes?: string; depois?: string; erro?: string }) {
  const id = useId();
  return (
    <div className={cn("flex min-w-0 flex-col gap-1", className)}>
      <label htmlFor={id} className={rotuloEscondido ? "sr-only" : "font-semibold"}>
        {rotulo}
      </label>
      <div className={cn("flex items-baseline gap-2 border-b-[3px] transition-[border-color] focus-within:border-pessego", erro ? "border-pessego" : "border-input")}>
        {antes && <span aria-hidden className="text-[1.3125rem] font-semibold text-muted-foreground">{antes}</span>}
        <input
          id={id}
          type="text"
          inputMode="decimal"
          autoComplete="off"
          placeholder="0"
          aria-invalid={erro ? true : undefined}
          aria-describedby={erro ? `${id}-erro` : undefined}
          {...props}
          className="h-16 w-full min-w-0 bg-transparent text-[2.25rem] font-extrabold caret-pessego outline-none placeholder:text-muted-foreground/60"
        />
        {depois && <span aria-hidden className="text-[1.3125rem] font-semibold text-muted-foreground">{depois}</span>}
      </div>
      {erro && <Falta id={`${id}-erro`}>{erro}</Falta>}
    </div>
  );
}

/** O que ainda falta para seguir. Acolhe: sem vermelho e sem "erro". */
export function Falta({ id, children }: { id?: string; children: ReactNode }) {
  return (
    <p id={id} role="alert" className="mt-1.5 flex items-baseline gap-2.5 text-base font-semibold">
      <span aria-hidden className="size-2 shrink-0 rounded-full bg-pessego" />
      {children}
    </p>
  );
}

/** Um pulo cuja altura acompanha o valor: alto é a semana cheia, baixo é a mínima. */
export function PuloDeAltura({ altura, className }: { altura: number; className?: string }) {
  return (
    <svg aria-hidden viewBox="0 0 88 60" className={cn("h-12 w-17 shrink-0 overflow-visible", className)} fill="none">
      <path
        d="M6 54A35 46 0 0 1 76 54"
        stroke="currentColor"
        strokeWidth="7"
        strokeLinecap="round"
        vectorEffect="non-scaling-stroke"
        className="transition-transform duration-300 ease-out motion-reduce:transition-none"
        style={{ transform: `scaleY(${Math.min(1, Math.max(0.12, altura))})`, transformOrigin: "0 54px" }}
      />
      <circle cx="76" cy="54" r="7.5" className="fill-pessego" />
    </svg>
  );
}

/** Um dos dois combinados (normal e mínimo, ou normal e apertado), com o pulo ao lado. */
export function Combinado({ nome, altura, children, controles }: { nome: string; altura: number; children: ReactNode; controles?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-3 py-4">
      <PuloDeAltura altura={altura} className="text-salvia" />
      <div className="flex-1 whitespace-nowrap">
        <p className="text-muted-foreground">{nome}</p>
        <p className="text-[1.625rem] leading-tight font-extrabold">{children}</p>
      </div>
      {controles}
    </div>
  );
}

interface PropsDeMaisOuMenos {
  valor: number;
  minimo: number;
  maximo: number;
  rotulo: string;
  /** O que fica entre os dois botões. */
  meio?: ReactNode;
  aoMudar: (valor: number) => void;
}

export function MaisOuMenos({ valor, minimo, maximo, rotulo, meio, aoMudar }: PropsDeMaisOuMenos) {
  return (
    <div className={cn("flex items-center", !meio && "gap-2")}>
      <BotaoRedondo rotulo={`Diminuir ${rotulo}`} desligado={valor <= minimo} onClick={() => aoMudar(valor - 1)} d="M4 10H16" />
      {meio}
      <BotaoRedondo rotulo={`Aumentar ${rotulo}`} desligado={valor >= maximo} onClick={() => aoMudar(valor + 1)} d="M4 10H16M10 4V16" />
    </div>
  );
}

// aria-disabled em vez de disabled: no limite, o foco do teclado não se perde.
export function BotaoRedondo({ rotulo, desligado = false, onClick, d, className }: { rotulo: string; desligado?: boolean; onClick: () => void; d: string; className?: string }) {
  return (
    <button
      type="button"
      aria-label={rotulo}
      aria-disabled={desligado || undefined}
      onClick={desligado ? undefined : onClick}
      className={cn(
        "flex size-13 items-center justify-center rounded-full border-2 border-input transition-[scale,background-color] duration-100 hover:bg-white/10 active:scale-90 aria-disabled:opacity-40 motion-reduce:transition-none",
        className,
      )}
    >
      <Traco d={d} />
    </button>
  );
}

export function Traco({ d }: { d: string }) {
  return (
    <svg aria-hidden viewBox="0 0 20 20" className="size-5" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round">
      <path d={d} />
    </svg>
  );
}

/** Conta ou recado vindo da Api, num balão claro. Fica esmaecido enquanto a conta nova não chega. */
export function Conta({ atrasada, children }: { atrasada?: boolean; children: ReactNode }) {
  return (
    <div aria-live="polite" className={cn("rounded-2xl bg-salvia p-4 text-sombra transition-opacity", atrasada && "opacity-60")}>
      {children}
    </div>
  );
}
