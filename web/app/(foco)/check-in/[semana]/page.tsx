import type { Metadata } from "next";
import { FazerCheckIn } from "./FazerCheckIn";

export const metadata: Metadata = { title: "Check-in" };

export default async function PaginaDoCheckIn({ params }: PageProps<"/check-in/[semana]">) {
  return <FazerCheckIn semana={(await params).semana} />;
}
