export function makeEmpty(size) {
    return Array.from({ length: size.h }, () => Array.from({ length: size.w }, () => ({ id: -1, color: -1, special: 0 /* Special.None */ })));
}
export function cloneBoard(b) {
    return b.map(row => row.map(c => ({ ...c })));
}
export function inBounds(size, x, y) {
    return x >= 0 && y >= 0 && x < size.w && y < size.h;
}
export const DIR4 = [{ x: 1, y: 0 }, { x: -1, y: 0 }, { x: 0, y: 1 }, { x: 0, y: -1 }];
export function boardHash(b) {
    let h1 = 2166136261 >>> 0; // FNV-1a 32-bit
    for (let y = 0; y < b.length; y++)
        for (let x = 0; x < b[0].length; x++) {
            const c = b[y][x];
            h1 ^= c.color & 0xff;
            h1 = Math.imul(h1, 16777619);
            h1 ^= c.special & 0xff;
            h1 = Math.imul(h1, 16777619);
        }
    return (h1 >>> 0).toString(16).padStart(8, "0");
}
