import type { Board, Coord, Size } from "./types.js";
import { Special } from "./types.js";

export function makeEmpty(size: Size): Board {
  return Array.from({ length: size.h }, () => Array.from({ length: size.w }, () => ({ id: -1, color: -1, special: Special.None })));
}

export function cloneBoard(b: Board): Board {
  return b.map(row => row.map(c => ({...c})));
}

export function inBounds(size: Size, x: number, y: number): boolean {
  return x >= 0 && y >= 0 && x < size.w && y < size.h;
}

export const DIR4: Coord[] = [ {x:1,y:0}, {x:-1,y:0}, {x:0,y:1}, {x:0,y:-1} ];

// FNV-1a 32-bit hash function
export function fnv1a32(data: string): string {
  let hash = 0x811c9dc5; // FNV offset basis
  const prime = 0x01000193; // FNV prime
  
  for (let i = 0; i < data.length; i++) {
    hash ^= data.charCodeAt(i);
    hash = (hash * prime) >>> 0; // Keep 32 bits
  }
  
  return hash.toString(16).padStart(8, '0');
}

// Compute board hash from color array
export function boardHash(colors: number[], width: number, height: number): string {
  const data = colors.map(c => c.toString()).join(',');
  return fnv1a32(data);
}

// Convert board to color array
export function boardToColors(board: any[][]): number[] {
  const height = board.length;
  const width = board[0].length;
  const colors: number[] = [];
  
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      colors.push(board[y][x].color);
    }
  }
  
  return colors;
}