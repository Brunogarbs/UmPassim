import type { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Alert, AlertDescription } from "./ui/alert";

/** Recado na tela. `atencao` pede algo da pessoa: usa pêssego, nunca vermelho. */
export function Aviso({ tom = "info", children, className }: { tom?: "atencao" | "info"; children: ReactNode; className?: string }) {
  return (
    <Alert role={tom === "atencao" ? "alert" : "status"} className={cn("text-sombra", tom === "atencao" ? "border-pessego bg-[#ffe4d8]" : "border-salvia bg-salvia", className)}>
      <AlertDescription>{children}</AlertDescription>
    </Alert>
  );
}
