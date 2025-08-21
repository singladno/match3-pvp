export type Coord = { x: number, y: number };
export type Size = { w: number, h: number };
type Cell = { color: number };
type Board = Cell[][];

export function fromColorFlat(arr: number[], W: number, H: number): Board {
  const out: Board = Array.from({ length: H }, () => Array.from({ length: W }, () => ({ color: 0 })));
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) out[y][x].color = arr[y * W + x];
  return out;
}
export function toColorFlat(b: Board): number[] {
  const H = b.length, W = b[0].length, out = new Array(W * H);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) out[y * W + x] = b[y][x].color;
  return out;
}

export function applySwap(b: Board, a: Coord, c: Coord): Board {
  const o = b.map(r => r.map(c => ({ ...c })));
  const t = o[a.y][a.x];
  o[a.y][a.x] = o[c.y][c.x];
  o[c.y][c.x] = t;
  return o;
}

function findMatchesAll(b: Board): [number, number][][] {
  const H = b.length, W = b[0].length;
  const groups: [number, number][][] = [];
  // horizontal
  for (let y = 0; y < H; y++) {
    let run = 1;
    for (let x = 1; x <= W; x++) {
      if (x < W && b[y][x].color === b[y][x - 1].color) run++;
      else {
        if (run >= 3) {
          const g: [number, number][] = [];
          for (let k = x - run; k < x; k++) g.push([y, k]);
          groups.push(g);
        }
        run = 1;
      }
    }
  }
  // vertical
  for (let x = 0; x < W; x++) {
    let run = 1;
    for (let y = 1; y <= H; y++) {
      if (y < H && b[y][x].color === b[y - 1][x].color) run++;
      else {
        if (run >= 3) {
          const g: [number, number][] = [];
          for (let k = y - run; k < y; k++) g.push([k, x]);
          groups.push(g);
        }
        run = 1;
      }
    }
  }
  return groups;
}

function removeGroups(b: Board, groups: [number, number][][]): Board {
  const o = b.map(r => r.map(c => ({ ...c })));
  for (const g of groups) for (const [y, x] of g) o[y][x] = { color: -1 };
  return o;
}

function collapse(b: Board): Board {
  const H = b.length, W = b[0].length;
  const o: Array<Array<Cell>> = Array.from({ length: H }, () => Array.from({ length: W }, () => ({ color: -1 })));
  for (let x = 0; x < W; x++) {
    let dst = H - 1;
    for (let y = H - 1; y >= 0; y--) {
      if (b[y][x].color >= 0) {
        o[dst][x] = { color: b[y][x].color };
        dst--;
      }
    }
  }
  return o;
}

export type StagedResult = {
  ok: boolean;
  removedCount: number;
  afterRemove: number[];   // flat, holes=-1
  afterCollapse: number[]; // flat, holes=-1
  size: Size;
};

export function simulateOneWaveNoFill(flat: number[], size: Size, move: { a: Coord, b: Coord }): StagedResult {
  const board = fromColorFlat(flat, size.w, size.h);
  const swapped = applySwap(board, move.a, move.b);
  const groups = findMatchesAll(swapped);
  if (groups.length === 0) {
    return { ok: false, removedCount: 0, afterRemove: toColorFlat(swapped), afterCollapse: toColorFlat(swapped), size };
  }
  const removed = removeGroups(swapped, groups);
  const collapsed = collapse(removed);
  const removedCount = groups.reduce((s, g) => s + g.length, 0);
  return { ok: true, removedCount, afterRemove: toColorFlat(removed), afterCollapse: toColorFlat(collapsed), size };
}
