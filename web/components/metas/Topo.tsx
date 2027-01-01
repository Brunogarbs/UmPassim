import Link from "next/link";
import { Pulo } from "@/components/Marca";
import { Traco } from "./Pecas";

/** Onde a pessoa está e a saída para o início. */
export function Topo({ etapa, children }: { etapa: string; children?: React.ReactNode }) {
  return (
    <header className="mb-6">
      <div className="flex items-center justify-between gap-3">
        <p className="flex items-center gap-2.5 font-semibold">
          <Pulo className="h-5" />
          {etapa}
        </p>
        <Link href="/" aria-label="Fechar e voltar ao início" className="-mr-3 flex size-11 items-center justify-center rounded-full hover:bg-white/10">
          <Traco d="M4 4L16 16M16 4L4 16" />
        </Link>
      </div>
      {children}
    </header>
  );
}
