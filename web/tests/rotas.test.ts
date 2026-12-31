import { describe, expect, it } from "vitest";
import { ehLoginDireto } from "@/lib/rotas";

describe("ehLoginDireto", () => {
  it.each(["auth/login", "Auth/Login", "AUTH/LOGIN", "auth/login/", "auth/./login", "goals/../auth/login"])("Barra_%s", (rota) => expect(ehLoginDireto(rota)).toBe(true));
  it.each(["auth/register", "goals", "auth/login-historico", "goals/auth/login"])("Deixa_passar_%s", (rota) => expect(ehLoginDireto(rota)).toBe(false));
});
