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
  className,
  ...props
}: Omit<ComponentProps<"input">, "id" | "name"> & {
  rotulo: string;
  erro?: string;
  ajuda?: ReactNode;
  nome: string;
  /** Botão sobre o canto direito do campo. */
  dentro?: ReactNode;
}) {
  // Gerado: o Next guarda a tela anterior escondida, e dois campos com o mesmo id trocariam os rótulos.
  const id = useId();
  const idDaDescricao = erro ? `${id}-erro` : ajuda ? `${id}-ajuda` : undefined;
  return (
    <div className={cn("flex flex-col gap-1.5", className)}>
      <Label htmlFor={id}>{rotulo}</Label>
      <div className="relative">
        <Input id={id} name={nome} aria-invalid={erro ? true : undefined} aria-describedby={idDaDescricao} {...props} className={dentro ? "pr-12" : undefined} />
        {dentro}
      </div>
      {erro ? (
        <p id={`${id}-erro`} className="text-base font-semibold">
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
