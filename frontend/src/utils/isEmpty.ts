/** Vazio = null, undefined, texto em branco ou array sem itens. 0 e false NÃO são vazios. */
export const isEmpty = (value: unknown): boolean =>
    value === null ||
    value === undefined ||
    (typeof value === 'string' && value.trim() === '') ||
    (Array.isArray(value) && value.length === 0);
