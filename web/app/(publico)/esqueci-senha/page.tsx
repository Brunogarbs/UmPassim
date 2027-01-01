import type { Metadata } from "next";
import { FormularioDeEsqueciSenha } from "./FormularioDeEsqueciSenha";

export const metadata: Metadata = { title: "Esqueci a senha" };

export default function PaginaEsqueciSenha() {
  return <FormularioDeEsqueciSenha />;
}
