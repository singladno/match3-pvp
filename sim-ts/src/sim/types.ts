export type Coord = { x: number; y: number };
export type Size = { w: number; h: number };

export const enum Special { None=0, Row=1, Col=2, Bomb=3, Rainbow=4 }

export interface Cell { id: number; color: number; special: Special }
export type Board = Cell[][]; // [y][x]

export interface SimConfig {
  size: Size;          // default 8x8
  colors: number;      // default 5
  turnTimeMs?: number; // not used here
}

export interface WaveResult {
  removed: Coord[];
  createdSpecials: { at: Coord; special: Special }[];
  scoreDelta: number;
}

export interface MoveOutcome {
  applied: boolean;
  waves: WaveResult[];
  scoreDelta: number;
  board: Board;
  rngStep: number;
}