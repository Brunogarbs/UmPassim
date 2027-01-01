import type { Metadata } from "next";
import { DetalheDaMeta } from "./DetalheDaMeta";

export const metadata: Metadata = { title: "Meta" };

export default async function PaginaDaMeta({ params }: PageProps<"/metas/[id]">) {
  return <DetalheDaMeta id={(await params).id} />;
}
