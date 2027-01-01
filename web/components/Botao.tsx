import Link from "next/link";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { Button } from "./ui/button";

/** Botão que mostra que está trabalhando e não deixa enviar duas vezes. */
export function Botao({ carregando = false, disabled, children, ...props }: ComponentProps<typeof Button> & { carregando?: boolean }) {
  // Com asChild, quem manda é o filho (um link); o Slot só aceita um.
  if (props.asChild) return <Button {...props}>{children}</Button>;
  return (
    <Button type="button" {...props} aria-busy={carregando || undefined} disabled={disabled || carregando}>
      {carregando && <span aria-hidden className="size-4 animate-spin rounded-full border-2 border-current border-r-transparent motion-reduce:animate-none" />}
      {children}
    </Button>
  );
}

export function LinkBotao({ variant, size, className, ...props }: ComponentProps<typeof Link> & Pick<ComponentProps<typeof Button>, "variant" | "size">) {
  return (
    <Button asChild variant={variant} size={size} className={className}>
      <Link {...props} />
    </Button>
  );
}

/** Link no meio da tela, com área de toque de botão. */
export function LinkDeTexto({ className, ...props }: ComponentProps<typeof Link>) {
  return <Link {...props} className={cn("inline-flex min-h-11 items-center font-semibold text-destaque underline-offset-4 hover:underline", className)} />;
}
