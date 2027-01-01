import type { Metadata } from "next";
import { AtivarMeta } from "./AtivarMeta";

export const metadata: Metadata = { title: "Trazer meta do Radar" };

export default async function PaginaAtivarMeta({ params }: PageProps<"/metas/[id]/ativar">) {
  return <AtivarMeta id={(await params).id} />;
}
