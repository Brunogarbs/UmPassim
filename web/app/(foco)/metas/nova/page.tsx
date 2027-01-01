import type { Metadata } from "next";
import { MontarMetas } from "./MontarMetas";

export const metadata: Metadata = { title: "Montar metas" };

export default function PaginaNovasMetas() {
  return <MontarMetas />;
}
