import Link from "next/link";
import { Suspense } from "react";
import { Carregando } from "@/components/Carregando";
import { Marca } from "@/components/Marca";

export default function LayoutDoApp({ children }: LayoutProps<"/">) {
  return (
    <>
      <header className="sobre-mata bg-mata px-6 pt-[calc(1.25rem+env(safe-area-inset-top))] pb-3 text-white">
        <div className="mx-auto flex max-w-xl items-center justify-between">
          <Link href="/" className="inline-flex min-h-11 items-center">
            <Marca />
          </Link>
          <Link href="/conta" className="inline-flex min-h-11 items-center font-semibold">
            Minha conta
          </Link>
        </div>
      </header>
      <main className="mx-auto w-full max-w-xl flex-1 px-6 pt-7 pb-[calc(2.5rem+env(safe-area-inset-bottom))] sm:px-0">
        <Suspense fallback={<Carregando />}>{children}</Suspense>
      </main>
    </>
  );
}
