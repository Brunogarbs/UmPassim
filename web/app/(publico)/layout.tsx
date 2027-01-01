import { Suspense } from "react";
import { AcordarServidor } from "@/components/AvisoDeEspera";
import { Carregando } from "@/components/Carregando";
import { Marca } from "@/components/Marca";

export default function LayoutPublico({ children }: LayoutProps<"/">) {
  return (
    <div className="sobre-mata flex flex-1 flex-col">
      <AcordarServidor />
      <div className="mx-auto flex w-full max-w-md flex-1 flex-col px-6 pt-[calc(1.5rem+env(safe-area-inset-top))] pb-[calc(2rem+env(safe-area-inset-bottom))] sm:pt-16">
        <header>
          <Marca />
        </header>
        <main className="flex flex-1 flex-col pt-6">
          <Suspense fallback={<Carregando linhas={2} />}>{children}</Suspense>
        </main>
      </div>
    </div>
  );
}
