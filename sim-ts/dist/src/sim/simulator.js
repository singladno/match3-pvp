import { collapse } from "./collapse.js";
import { fillHoles } from "./fill.js";
import { markSpecials } from "./markSpecials.js";
import { findMatches } from "./matches.js";
import { boardHash, boardToColors } from "./util.js";
export function makeInitialBoard(cfg, rng) {
    const b = Array.from({ length: cfg.size.h }, () => Array.from({ length: cfg.size.w }, () => ({ id: -1, color: -1, special: 0 /* Special.None */ })));
    // Debug: check first few colors
    console.log(`[SIM] RNG test - first 10 colors:`);
    for (let i = 0; i < 10; i++) {
        const color = rng.color(cfg.colors);
        console.log(`[SIM]   color(${cfg.colors}) = ${color}`);
    }
    for (let y = 0; y < cfg.size.h; y++)
        for (let x = 0; x < cfg.size.w; x++) {
            b[y][x] = { id: y * cfg.size.w + x, color: rng.color(cfg.colors), special: 0 /* Special.None */ };
        }
    // Debug: check color distribution
    const colorCounts = [0, 0, 0, 0, 0];
    for (let y = 0; y < cfg.size.h; y++)
        for (let x = 0; x < cfg.size.w; x++) {
            const color = b[y][x].color;
            if (color >= 0 && color < 5)
                colorCounts[color]++;
        }
    console.log(`[SIM] Color distribution: [${colorCounts.join(', ')}]`);
    const colors = boardToColors(b);
    const hash = boardHash(colors, cfg.size.w, cfg.size.h);
    console.log(`[SIM] Initial board created size=${cfg.size.w}x${cfg.size.h} colors=${cfg.colors} hash=${hash}`);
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
    if (!isAdjacent(move.a, move.b)) {
        console.log(`[SIM] simulateMove no-match adjacent=false`);
        return { applied: false, waves: [], scoreDelta: 0, board: board, rngStep: rng.step };
    }
    applySwap(b, move.a, move.b);
    let groups = findMatches(b, cfg.size);
    if (groups.length === 0) {
        console.log(`[SIM] simulateMove no-match groups=0`);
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
        // Count specials by type
        const specialCounts = { row: 0, col: 0, bomb: 0, rainbow: 0 };
        for (const s of specials) {
            switch (s.special) {
                case 1 /* Special.Row */:
                    specialCounts.row++;
                    break;
                case 2 /* Special.Col */:
                    specialCounts.col++;
                    break;
                case 3 /* Special.Bomb */:
                    specialCounts.bomb++;
                    break;
                case 4 /* Special.Rainbow */:
                    specialCounts.rainbow++;
                    break;
            }
        }
        for (const s of specials)
            b[s.at.y][s.at.x].special = s.special;
        for (const c of toRemove)
            b[c.y][c.x] = { id: -1, color: -1, special: 0 /* Special.None */ };
        const base = toRemove.length * 10;
        const mulPct = Math.min(100 + 25 * waveIndex, 250);
        const waveScore = Math.floor(base * mulPct / 100);
        total += waveScore;
        const colors = boardToColors(b);
        const hashBeforeCollapse = boardHash(colors, cfg.size.w, cfg.size.h);
        console.log(`[SIM] Wave#${waveIndex + 1} groups=${groups.length} removed=${toRemove.length} specials=${specials.length} baseScore=${base} mul=${mulPct}% waveScore=${waveScore} hashBeforeCollapse=${hashBeforeCollapse}`);
        if (specials.length > 0) {
            console.log(`[SIM] Specials: Row=${specialCounts.row} Col=${specialCounts.col} Bomb=${specialCounts.bomb} Rainbow=${specialCounts.rainbow}`);
        }
        waves.push({ removed: toRemove, createdSpecials: specials, scoreDelta: waveScore });
        collapse(b, cfg.size);
        fillHoles(b, cfg.size, cfg.colors, rng);
        const colorsAfter = boardToColors(b);
        const hashAfterFill = boardHash(colorsAfter, cfg.size.w, cfg.size.h);
        console.log(`[SIM] Collapse+Fill hashAfterFill=${hashAfterFill}`);
        waveIndex++;
    }
    const finalColors = boardToColors(b);
    const finalHash = boardHash(finalColors, cfg.size.w, cfg.size.h);
    console.log(`[SIM] MoveSummary waves=${waves.length} totalRemoved=${waves.reduce((sum, w) => sum + w.removed.length, 0)} totalSpecials=${waves.reduce((sum, w) => sum + w.createdSpecials.length, 0)} totalScoreDelta=${total} finalHash=${finalHash}`);
    return { applied: true, waves, scoreDelta: total, board: b, rngStep: rng.step };
}
