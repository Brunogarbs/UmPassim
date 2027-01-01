import { describe, expect, it } from "vitest";
import { caixaDeEmail } from "@/lib/caixaDeEmail";

describe("caixaDeEmail", () => {
  it.each([
    ["ana@gmail.com", "Gmail"],
    [" Ana@Hotmail.com ", "Outlook"],
    ["ana@yahoo.com.br", "Yahoo"],
    ["ana@icloud.com", "iCloud"],
  ])("Reconhece_%s", (email, nome) => expect(caixaDeEmail(email)?.nome).toBe(nome));
  it.each(["ana@empresa.com.br", "ana@gmail.com.golpe.com", "ana", ""])("Nao_adivinha_%s", (email) => expect(caixaDeEmail(email)).toBeUndefined());
});
