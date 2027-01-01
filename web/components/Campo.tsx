import { useId, type ComponentProps, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Input } from "./ui/input";
import { Label } from "./ui/label";

export function Campo({
  rotulo,
  erro,
  ajuda,
  nome,
  dentro,
  rotuloEscondido = false,
  className,
  ...props
}: Omit<ComponentProps<"input">, "id" | "name"> & {
  rotulo: string;
  erro?: string;
  ajuda?: ReactNode;
  nome: string;
  /** Botão sobre o canto direito do campo. */
  dentro?: ReactNode;
  /** Quando a pergunta da tela já diz o que é. */
  rotuloEscondido?: boolean;
}) {
  // Gerado: o Next guarda a tela anterior escondida, e dois campos com o mesmo id trocariam os rótulos.
  const id = useId();
  const idDaDescricao = erro ? `${id}-erro` : ajuda ? `${id}-ajuda` : undefined;
  return (
    <div className={cn("flex flex-col gap-1", className)}>
      <Label htmlFor={id} className={rotuloEscondido ? "sr-only" : undefined}>{rotulo}</Label>
      <div className="relative">
        <Input id={id} name={nome} aria-invalid={erro ? true : undefined} aria-describedby={idDaDescricao} {...props} className={dentro ? "pr-12" : undefined} />
        {dentro}
      </div>
      {erro ? (
        <p id={`${id}-erro`} className="mt-1.5 text-base font-semibold">
          {erro}
        </p>
      ) : ajuda ? (
        <p id={`${id}-ajuda`} className="text-base text-muted-foreground">
          {ajuda}
        </p>
      ) : null}
    </div>
  );
}
