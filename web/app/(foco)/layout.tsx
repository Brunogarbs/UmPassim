import { Suspense } from "react";
import { Carregando } from "@/components/Carregando";

/** Telas de uma tarefa só, sem o menu do app: toda a atenção na pergunta da vez. */
export default function LayoutDeFoco({ children }: LayoutProps<"/">) {
  return (
    <div className="sobre-mata flex flex-1 flex-col">
      <main className="mx-auto flex w-full max-w-md flex-1 flex-col px-6 pt-[calc(1rem+env(safe-area-inset-top))] pb-[calc(1.5rem+env(safe-area-inset-bottom))] sm:pt-10">
        <Suspense fallback={<Carregando linhas={2} />}>{children}</Suspense>
      </main>
    </div>
  );
}
