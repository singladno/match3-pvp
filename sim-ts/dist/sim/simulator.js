import { findMatches } from "./matches.js";
import { markSpecials } from "./markSpecials.js";
import { collapse } from "./collapse.js";
import { fillHoles } from "./fill.js";
export function makeInitialBoard(cfg, rng) {
    const b = Array.from({ length: cfg.size.h }, () => Array.from({ length: cfg.size.w }, () => ({ id: -1, color: -1, special: 0 /* Special.None */ })));
    for (let y = 0; y < cfg.size.h; y++)
        for (let x = 0; x < cfg.size.w; x++) {
            b[y][x] = { id: y * cfg.size.w + x, color: rng.color(cfg.colors), special: 0 /* Special.None */ };
        }
    return b;
}
export function isAdjacent(a, b) {
    const dx = Math.abs(a.x - b.x), dy = Math.abs(a.y - b.y);
    return (dx + dy) === 1;
}
export function applySwap(board, a, b) {
    const t = board[a.y][a.x];
    board[a.y][a.x] = board[b.y][b.x];
    board[b.y][b.x] = t;
}
export function simulateMove(board, cfg, move, rng) {
    const b = board.map(row => row.map(c => ({ ...c })));
    if (!isAdjacent(move.a, move.b))
        return { applied: false, waves: [], scoreDelta: 0, board: b, rngStep: rng.step };
    applySwap(b, move.a, move.b);
    let groups = findMatches(b, cfg.size);
    if (groups.length === 0) {
        return { applied: false, waves: [], scoreDelta: 0, board: board, rngStep: rng.step };
    }
    const waves = [];
    let total = 0;
    let waveIndex = 0;
    while (true) {
        groups = findMatches(b, cfg.size);
        if (groups.length === 0)
            break;
        const { toRemove, specials } = markSpecials(b, cfg.size, groups);
        for (const s of specials)
            b[s.at.y][s.at.x].special = s.special;
        for (const c of toRemove)
            b[c.y][c.x] = { id: -1, color: -1, special: 0 /* Special.None */ };
        const base = toRemove.length * 10;
        const mulPct = Math.min(100 + 25 * waveIndex, 250);
        const waveScore = Math.floor(base * mulPct / 100);
        total += waveScore;
        waves.push({ removed: toRemove, createdSpecials: specials, scoreDelta: waveScore });
        collapse(b, cfg.size);
        fillHoles(b, cfg.size, cfg.colors, rng);
        waveIndex++;
    }
    return { applied: true, waves, scoreDelta: total, board: b, rngStep: rng.step };
}
