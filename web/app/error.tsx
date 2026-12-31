"use client";

import { useEffect } from "react";
import { Botao, LinkBotao } from "@/components/Botao";
import { TelaDeAviso } from "@/components/TelaDeAviso";

/** Falha inesperada ao desenhar uma página. Erros da Api não passam por aqui: cada tela mostra o seu. */
export default function ErroInesperado({ error, retry }: { error: unknown; retry: () => void }) {
  useEffect(() => {
    console.error(error);
  }, [error]);
  return (
    <TelaDeAviso titulo="A página não abriu" texto="Foi algo do nosso lado. Tente de novo daqui a pouco.">
      <Botao onClick={retry}>Tentar de novo</Botao>
      <LinkBotao href="/" variant="outline">
        Ir para o início
      </LinkBotao>
    </TelaDeAviso>
  );
}
