import type { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Alert, AlertDescription } from "./ui/alert";

/** Recado na tela. `atencao` pede algo da pessoa: usa pêssego, nunca vermelho. */
export function Aviso({ tom = "info", children, className }: { tom?: "atencao" | "info"; children: ReactNode; className?: string }) {
  return (
    <Alert role={tom === "atencao" ? "alert" : "status"} className={cn(tom === "atencao" ? "border-pessego bg-pessego/25" : "border-salvia bg-salvia", className)}>
      <AlertDescription>{children}</AlertDescription>
    </Alert>
  );
}
