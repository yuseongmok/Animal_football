export const DRAW_COST = 300;
// Rejection sampling avoids modulo bias: every remaining animal has equal odds.
export function uniformIndex(count, next = () => crypto.getRandomValues(new Uint32Array(1))[0]) {
 if (!Number.isInteger(count) || count < 1) throw Error('Empty draw pool');
 const limit = 4294967296 - 4294967296 % count;
 let n; do { n = next(); } while (n >= limit);
 return n % count;
}
