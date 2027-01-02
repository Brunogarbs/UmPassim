import type { Metadata } from "next";
import { Replanejar } from "./Replanejar";

export const metadata: Metadata = { title: "Mudar o plano" };

export default async function PaginaReplanejar({ params }: PageProps<"/metas/[id]/replanejar">) {
  return <Replanejar id={(await params).id} />;
}
