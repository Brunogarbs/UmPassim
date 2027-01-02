import type { CSSProperties } from "react";
import { LinkBotao } from "@/components/Botao";
import { Titulo } from "@/components/Titulo";
import { diaEMes } from "@/lib/formato";
import { TIPOS } from "@/lib/metas/catalogo";
import type { MetaEmMontagem, Rascunho } from "@/lib/metas/rascunho";

const semanal = ({ sub }: MetaEmMontagem) => !sub || !!TIPOS[sub].unidade;

export function Pronto({ criadas: { metas }, primeiraSemana, primeiras }: { criadas: Rascunho; primeiraSemana: { inicio: string; fim: string }; primeiras: boolean }) {
  return (
    <div className="pergunta flex flex-1 flex-col gap-7" style={{ "--de": "40px" } as CSSProperties}>
      <div role="status">
        <Titulo titulo={metas.length === 0 ? "Guardado no Radar." : primeiras ? "Pronto. Agora é um passim por semana." : "Pronto. Entrou no seu plano."}>
          {metas.length === 0
            ? "Quando abrir uma vaga, é só trazer para agora."
            : metas.some(semanal)
              ? `Sua primeira semana começa segunda, ${diaEMes(primeiraSemana.inicio)}. No domingo, dia ${Number(primeiraSemana.fim.slice(8))}, a gente faz o check-in em 2 minutos.`
              : "Estas metas se registram uma vez por mês."}
        </Titulo>
      </div>
      <LinkBotao href="/" className="mt-auto">
        Ver minhas metas
      </LinkBotao>
    </div>
  );
}
