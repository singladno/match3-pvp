import { describe, expect, it } from 'vitest';
import { SimRng } from '../dist/src/prng/pcg32.js';
import { makeInitialBoard, simulateMove } from '../dist/src/sim/simulator.js';

interface SimConfig {
  size: { w: 8; h: 8 };
  colors: 5;
}

describe('Simple Match-3 Test', () => {
  const cfg: SimConfig = { size: { w: 8, h: 8 }, colors: 5 };
  const rng = new SimRng(123n);

  it('Basic no-match test', () => {
    const board = makeInitialBoard(cfg, rng);
    
    // Test non-adjacent swap
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 2, y: 0 } 
    }, rng);
    
    expect(result.applied).toBe(false);
    expect(result.scoreDelta).toBe(0);
    expect(result.waves).toHaveLength(0);
    
    console.log(`[TEST] BasicNoMatch PASS applied:${result.applied} scoreDelta:${result.scoreDelta}`);
  });
});
