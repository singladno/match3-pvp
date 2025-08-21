import type { Board, Size } from "./types.js";
import { SimRng } from "../prng/pcg32.js";
import { Special } from "./types.js";

let _id = 0; const nextId = () => (++_id);

export function fillHoles(b: Board, size: Size, colors: number, rng: SimRng) {
  for (let x = 0; x < size.w; x++) {
    for (let y = 0; y < size.h; y++) {
      if (b[y][x].id === -1) {
        b[y][x] = { id: nextId(), color: rng.color(colors), special: Special.None };
      }
    }
  }
}