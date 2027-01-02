import { useId, type ComponentProps, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Falta } from "./Falta";

/** O papel claro onde se escreve, igual sobre o verde e sobre o fundo claro. */
export const PAPEL = "papel rounded-[1.25rem] border-2 border-input transition-[border-color,box-shadow] duration-200 focus-within:border-pessego focus-within:shadow-[0_0_0_2px_var(--pessego)]";

interface Props extends Omit<ComponentProps<"input">, "id" | "name"> {
  rotulo: string;
  nome: string;
  erro?: string;
  ajuda?: ReactNode;
  /** A resposta está boa: aparece um visto no canto. */
  certo?: boolean;
  /** Botão no canto direito do campo. */
  dentro?: ReactNode;
  /** Quando a pergunta da tela já diz o que é. */
  rotuloEscondido?: boolean;
  /** Resposta longa: o campo cresce com o texto. */
  longo?: boolean;
}

export function Campo({ rotulo, erro, ajuda, nome, certo = false, dentro, rotuloEscondido = false, longo = false, className, placeholder, ...props }: Props) {
  // Gerado: o Next guarda a tela anterior escondida, e dois campos com o mesmo id trocariam os rótulos.
  const id = useId();
  const comuns = {
    id,
    name: nome,
    "aria-invalid": erro ? true : undefined,
    "aria-describedby": erro ? `${id}-erro` : ajuda ? `${id}-ajuda` : undefined,
    // O espaço faz o :placeholder-shown valer mesmo sem exemplo; é ele que diz se o rótulo desce.
    placeholder: placeholder ?? " ",
    className: cn(
      "peer block w-full min-w-0 bg-transparent px-4.5 text-[1.1875rem] font-semibold caret-mata outline-none placeholder:font-normal placeholder:text-muted-foreground disabled:opacity-60",
      rotuloEscondido ? "py-4.5" : "pt-7.5 pb-2.5 not-focus:placeholder:text-transparent",
      (dentro || certo) && "pr-14",
    ),
  };
  return (
    <div className={className}>
      <div className={cn(PAPEL, "relative", erro && "border-pessego")}>
        {longo ? (
          <textarea {...(props as ComponentProps<"textarea">)} {...comuns} rows={2} className={cn(comuns.className, "field-sizing-content max-h-60 min-h-22 resize-none leading-snug")} />
        ) : (
          <input {...props} {...comuns} className={cn(comuns.className, "h-16", props.type === "date" && "appearance-none text-left")} />
        )}
        <label
          htmlFor={id}
          className={
            rotuloEscondido
              ? "sr-only"
              : cn(
                  "pointer-events-none absolute top-2.5 left-4.5 origin-left text-[0.9375rem] leading-tight font-semibold text-muted-foreground transition-transform duration-200 ease-out motion-reduce:transition-none",
                  // Vazio e sem foco, o rótulo ocupa o lugar da resposta.
                  "peer-not-focus:peer-placeholder-shown:translate-y-3 peer-not-focus:peer-placeholder-shown:scale-[1.2]",
                )
          }
        >
          {rotulo}
        </label>
        {dentro ?? (certo && !erro && <Certo />)}
      </div>
      {erro ? (
        <Falta id={`${id}-erro`}>{erro}</Falta>
      ) : ajuda ? (
        <p id={`${id}-ajuda`} className="mt-1.5 text-base text-muted-foreground">
          {ajuda}
        </p>
      ) : null}
    </div>
  );
}

/** O visto se desenha e o círculo dá um pulso. */
function Certo() {
  return (
    <span aria-hidden className="confirmar pointer-events-none absolute top-1/2 right-4.5 -mt-3.5 flex size-7 items-center justify-center rounded-full bg-mata text-white">
      <Visto className="size-4" />
    </span>
  );
}

export function Visto({ className }: { className?: string }) {
  return (
    <svg aria-hidden viewBox="0 0 16 16" className={className} fill="none" stroke="currentColor" strokeWidth="2.75" strokeLinecap="round" strokeLinejoin="round">
      <path d="M3 8.5l3.2 3.2L13 4.8" pathLength="1" className="riscar" />
    </svg>
  );
}
