import type { Coord, Size } from "./types.js";
import { Special } from "./types.js";

export interface MarkResult { toRemove: Coord[]; specials: {at:Coord; special:Special}[] }

export function markSpecials(_: any, size: Size, groups: {cells:Coord[], horizontal?:boolean, vertical?:boolean}[]): MarkResult {
  const toRemove: Coord[] = [];
  const specials: {at:Coord; special:Special}[] = [];

  const occ = new Map<string, number>();
  for (const g of groups) for (const c of g.cells) {
    const k = c.x+","+c.y; occ.set(k, (occ.get(k)||0)+1);
  }

  const focus = (cells: Coord[]): Coord => cells.reduce((best,c)=> (c.y>best.y || (c.y===best.y && c.x>best.x))?c:best, cells[0]);

  for (const g of groups) {
    const len = g.cells.length;
    const f = focus(g.cells);
    const hasIntersection = g.cells.some(c => (occ.get(c.x+","+c.y)||0) > 1);

    if (len>=5) {
      specials.push({at:f, special: Special.Rainbow});
      for (const c of g.cells) if (!(c.x===f.x && c.y===f.y)) toRemove.push(c);
      continue;
    }

    if (hasIntersection) {
      specials.push({at:f, special: Special.Bomb});
      for (const c of g.cells) if (!(c.x===f.x && c.y===f.y)) toRemove.push(c);
      continue;
    }

    if (len===4) {
      if (g.horizontal) specials.push({at:f, special: Special.Row});
      else if (g.vertical) specials.push({at:f, special: Special.Col});
      for (const c of g.cells) if (!(c.x===f.x && c.y===f.y)) toRemove.push(c);
      continue;
    }

    if (len===3) {
      for (const c of g.cells) toRemove.push(c);
    }
  }

  const uniq = new Map<string, Coord>();
  for (const c of toRemove) uniq.set(c.x+","+c.y, c);
  return { toRemove: [...uniq.values()], specials };
}