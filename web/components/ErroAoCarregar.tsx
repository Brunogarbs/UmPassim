"use client";

import type { ErroDaApi } from "@/lib/erros";
import { Aviso } from "./Aviso";
import { Botao } from "./Botao";

export function ErroAoCarregar({ erro, tentarDeNovo }: { erro: ErroDaApi; tentarDeNovo: () => void }) {
  return (
    <div className="flex flex-col gap-3">
      <Aviso tom="atencao">{erro.message}</Aviso>
      <Botao variant="outline" onClick={tentarDeNovo}>
        Tentar de novo
      </Botao>
    </div>
  );
}
