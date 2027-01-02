"use client";

import { LinkBotao } from "@/components/Botao";
import { useApi } from "@/lib/api";
import { convite } from "@/lib/ritmo/textos";
import type { Ritmo } from "@/lib/tipos";
import { Sequencia } from "./Sequencia";

/** No início: a sequência e, se alguma meta pede, o convite para rever. Sem resposta, o início segue sem isto. */
export function ResumoDoRitmo() {
  const { data } = useApi<Ritmo>("pace");
  if (!data) return null;
  const rever = convite(data.metas.filter((m) => m.pedeRevisao).length);
  return (
    <Sequencia ritmo={data}>
      {rever && <p className="font-semibold">{rever}</p>}
      <LinkBotao href="/ritmo" variant={rever ? "default" : "outline"}>
        Ver seu ritmo
      </LinkBotao>
    </Sequencia>
  );
}
