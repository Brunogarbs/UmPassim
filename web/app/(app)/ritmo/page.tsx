import type { Metadata } from "next";
import { SeuRitmo } from "./SeuRitmo";

export const metadata: Metadata = { title: "Seu ritmo" };

export default function PaginaDoRitmo() {
  return <SeuRitmo />;
}
