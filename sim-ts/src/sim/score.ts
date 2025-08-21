import type { Coord } from "./types.js";

export function waveMultiplierPct(waveIndex: number): number {
  return Math.min(100 + 25*waveIndex, 250);
}

export function baseScore(removed: Coord[]): number {
  return removed.length * 10;
}