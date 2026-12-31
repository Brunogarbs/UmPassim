import { Suspense } from "react";
import { AcordarServidor } from "@/components/AvisoDeEspera";
import { Carregando } from "@/components/Carregando";
import { Marca } from "@/components/Marca";

export default function LayoutPublico({ children }: LayoutProps<"/">) {
  return (
    <>
      <AcordarServidor />
      <header className="bg-mata px-6 pt-[calc(2.5rem+env(safe-area-inset-top))] pb-7 text-white">
        <div className="mx-auto max-w-sm">
          <Marca grande />
          <p className="mt-2.5">Um passim por semana.</p>
        </div>
      </header>
      <main className="mx-auto w-full max-w-sm flex-1 px-6 pt-7 pb-[calc(2.5rem+env(safe-area-inset-bottom))] sm:px-0">
        <Suspense fallback={<Carregando linhas={2} />}>{children}</Suspense>
      </main>
    </>
  );
}
