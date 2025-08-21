export function waveMultiplierPct(waveIndex) {
    return Math.min(100 + 25 * waveIndex, 250);
}
export function baseScore(removed) {
    return removed.length * 10;
}
