const CAIXAS: { nome: string; url: string; dominios: RegExp }[] = [
  { nome: "Gmail", url: "https://mail.google.com/", dominios: /^(gmail|googlemail)\.com$/ },
  { nome: "Outlook", url: "https://outlook.live.com/mail/", dominios: /^(outlook|hotmail|live|msn)\.com(\.br)?$/ },
  { nome: "Yahoo", url: "https://mail.yahoo.com/", dominios: /^(yahoo|ymail)\.com(\.br)?$/ },
  { nome: "iCloud", url: "https://www.icloud.com/mail", dominios: /^(icloud|me|mac)\.com$/ },
];

/** Onde a pessoa lê os e-mails, se der para saber pelo endereço. */
export function caixaDeEmail(email: string) {
  const dominio = email.trim().toLowerCase().split("@").at(-1) ?? "";
  return CAIXAS.find((c) => c.dominios.test(dominio));
}
