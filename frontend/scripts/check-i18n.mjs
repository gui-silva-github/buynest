// "i18n check": garante que PT-BR e en-US têm exatamente as mesmas chaves.
// Roda no CI - evita tela com chave crua ("products.new") em um dos idiomas.
import { readFileSync } from "node:fs";

const load = (lng) => JSON.parse(readFileSync(new URL(`../src/i18n/locales/${lng}.json`, import.meta.url), 'utf-8'));

const flatten = (obj, prefix = '') =>
    Object.entries(obj).flatMap(([key, value]) =>
        value && typeof value === 'object' ? flatten(value, `${prefix}${key}.`) : [`${prefix}${key}`], 
    );

const [base, ...others] = ['pt-BR', 'en-US'];
const baseKeys = new Set(flatten(load(base)));
let failed = false;

for (const lng of others) {
    const keys = new Set(flatten(load(lng)));
    const missing = [...baseKeys].filter((k) => !keys.has(k));
    const extra = [...keys].filter((k) => !baseKeys.has(k));
    if (missing.length || extra.length) {
        failed = true;
        console.error(`${lng}: faltando [${missing.join(', ')}] | sobrando [${extra.join(', ')}]`);
    } else {
        console.error(`${lng}: ${keys.size} chaves OK`);
    }
}

process.exit(failed ? 1 : 0);