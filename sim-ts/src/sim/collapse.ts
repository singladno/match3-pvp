import type { Board, Size } from "./types.js";
import { Special } from "./types.js";

export function collapse(b: Board, size: Size) {
  for (let x=0; x<size.w; x++) {
    let write = size.h - 1;
    for (let y = size.h - 1; y >= 0; y--) {
      if (b[y][x].id !== -1) {
        if (y !== write) { b[write][x] = b[y][x]; }
        write--;
      }
    }
    for (let y = write; y >= 0; y--) { b[y][x] = { id: -1, color: -1, special: Special.None }; }
  }
}