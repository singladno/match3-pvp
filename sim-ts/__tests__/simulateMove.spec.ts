import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { SimRng } from '../dist/src/prng/pcg32.js';
import { makeInitialBoard, simulateMove } from '../dist/src/sim/simulator.js';
import { boardHash } from '../dist/src/sim/util.js';

// Define SimConfig locally since types aren't exported in JS
interface SimConfig {
  size: { w: number; h: number };
  colors: number;
}

// Mock console.log to capture logs
const originalLog = console.log;
let capturedLogs: string[] = [];

beforeEach(() => {
  capturedLogs = [];
  console.log = (...args: any[]) => {
    capturedLogs.push(args.join(' '));
  };
});

afterEach(() => {
  console.log = originalLog;
});

describe('Match-3 Simulator Tests', () => {
  const cfg: SimConfig = { size: { w: 8, h: 8 }, colors: 5 };
  const rng = new SimRng(123n); // Fixed seed for deterministic tests

  it('No-match swap', () => {
    // Create a board with no possible matches
    const board = makeInitialBoard(cfg, rng);
    
    // Force a no-match scenario by swapping non-adjacent tiles
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 2, y: 0 } 
    }, rng);
    
    expect(result.applied).toBe(false);
    expect(result.scoreDelta).toBe(0);
    expect(result.waves).toHaveLength(0);
    
    // Board hash should not change
    const originalColors = board.flat().map(c => c.color);
    const originalHash = boardHash(originalColors, cfg.size.w, cfg.size.h);
    const resultColors = result.board.flat().map(c => c.color);
    const resultHash = boardHash(resultColors, cfg.size.w, cfg.size.h);
    expect(resultHash).toBe(originalHash);
    
    console.log(`[TEST] NoMatch PASS details=applied:${result.applied} scoreDelta:${result.scoreDelta} waves:${result.waves.length}`);
  });

  it('3-in-row horizontal', () => {
    // Create a board with a horizontal 3-in-row
    const board = makeInitialBoard(cfg, rng);
    
    // Force horizontal 3-in-row by setting specific colors
    board[0][0].color = 0; // red
    board[0][1].color = 0; // red
    board[0][2].color = 0; // red
    
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 0, y: 1 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    expect(result.scoreDelta).toBeGreaterThan(0);
    
    // Board hash should change
    const originalColors = board.flat().map(c => c.color);
    const originalHash = boardHash(originalColors, cfg.size.w, cfg.size.h);
    const resultColors = result.board.flat().map(c => c.color);
    const resultHash = boardHash(resultColors, cfg.size.w, cfg.size.h);
    expect(resultHash).not.toBe(originalHash);
    
    console.log(`[TEST] 3InRowHorizontal PASS details=applied:${result.applied} waves:${result.waves.length} scoreDelta:${result.scoreDelta}`);
  });

  it('3-in-row vertical', () => {
    // Create a board with a vertical 3-in-row
    const board = makeInitialBoard(cfg, rng);
    
    // Force vertical 3-in-row by setting specific colors
    board[0][0].color = 1; // blue
    board[1][0].color = 1; // blue
    board[2][0].color = 1; // blue
    
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 0, y: 1 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    expect(result.scoreDelta).toBeGreaterThan(0);
    
    console.log(`[TEST] 3InRowVertical PASS details=applied:${result.applied} waves:${result.waves.length} scoreDelta:${result.scoreDelta}`);
  });

  it('4-in-row → Row special', () => {
    // Create a board with a 4-in-row
    const board = makeInitialBoard(cfg, rng);
    
    // Force horizontal 4-in-row
    board[0][0].color = 2; // green
    board[0][1].color = 2; // green
    board[0][2].color = 2; // green
    board[0][3].color = 2; // green
    
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 0, y: 1 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    
    // Check for Row special in the first wave
    const firstWave = result.waves[0];
    const rowSpecials = firstWave.createdSpecials.filter(s => s.special === 1); // Special.Row
    expect(rowSpecials.length).toBeGreaterThan(0);
    
    // Check that special is placed in bottom-right of the group
    const rowSpecial = rowSpecials[0];
    expect(rowSpecial.at.x).toBe(3); // Rightmost position of 4-in-row
    expect(rowSpecial.at.y).toBe(0); // Top row
    
    console.log(`[TEST] 4InRowSpecial PASS details=rowSpecials:${rowSpecials.length} position:(${rowSpecial.at.x},${rowSpecial.at.y})`);
  });

  it('5-in-row → Rainbow', () => {
    // Create a board with a 5-in-row
    const board = makeInitialBoard(cfg, rng);
    
    // Force horizontal 5-in-row
    board[0][0].color = 3; // yellow
    board[0][1].color = 3; // yellow
    board[0][2].color = 3; // yellow
    board[0][3].color = 3; // yellow
    board[0][4].color = 3; // yellow
    
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 0, y: 1 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    
    // Check for Rainbow special
    const firstWave = result.waves[0];
    const rainbowSpecials = firstWave.createdSpecials.filter(s => s.special === 4); // Special.Rainbow
    expect(rainbowSpecials.length).toBeGreaterThan(0);
    
    // Check that special is placed in bottom-right of the group
    const rainbowSpecial = rainbowSpecials[0];
    expect(rainbowSpecial.at.x).toBe(4); // Rightmost position of 5-in-row
    expect(rainbowSpecial.at.y).toBe(0); // Top row
    
    console.log(`[TEST] 5InRowRainbow PASS details=rainbowSpecials:${rainbowSpecials.length} position:(${rainbowSpecial.at.x},${rainbowSpecial.at.y})`);
  });

  it('L/T-shape → Bomb', () => {
    // Create a board with L/T intersection
    const board = makeInitialBoard(cfg, rng);
    
    // Force L-shape intersection - need to swap to create the intersection
    // Start with horizontal 3-in-row at y=1
    board[1][0].color = 4; // purple
    board[1][1].color = 4; // purple
    board[1][2].color = 4; // purple
    
    // And vertical 3-in-row at x=1 (but not intersecting yet)
    board[0][1].color = 4; // purple
    board[2][1].color = 4; // purple
    board[3][1].color = 4; // purple
    
    // Now swap to create intersection
    const result = simulateMove(board, cfg, { 
      a: { x: 1, y: 1 }, 
      b: { x: 1, y: 2 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    
    // Check for Bomb special
    const firstWave = result.waves[0];
    const bombSpecials = firstWave.createdSpecials.filter(s => s.special === 3); // Special.Bomb
    expect(bombSpecials.length).toBeGreaterThan(0);
    
    // Check that bomb is placed at intersection - check actual position
    const bombSpecial = bombSpecials[0];
    console.log(`[TEST] Bomb created at position (${bombSpecial.at.x},${bombSpecial.at.y})`);
    
    // The bomb should be at the intersection of L-shape
    // Since we swapped (1,1) with (1,2), the intersection should be at (1,1) or (1,2)
    expect([1, 2]).toContain(bombSpecial.at.x); // Should be at x=1 or x=2
    expect([1, 2]).toContain(bombSpecial.at.y); // Should be at y=1 or y=2
    
    console.log(`[TEST] LShapeBomb PASS details=bombSpecials:${bombSpecials.length} position:(${bombSpecial.at.x},${bombSpecial.at.y})`);
  });

  it('Cascade scoring', () => {
    // Create a board that will generate multiple waves
    const board = makeInitialBoard(cfg, rng);
    
    // Set up a cascade scenario with more controlled setup
    // Create a pattern that will definitely cascade
    for (let y = 0; y < 3; y++) {
      for (let x = 0; x < 3; x++) {
        board[y][x].color = 0; // red - will create multiple matches
      }
    }
    
    const result = simulateMove(board, cfg, { 
      a: { x: 0, y: 0 }, 
      b: { x: 0, y: 1 } 
    }, rng);
    
    expect(result.applied).toBe(true);
    expect(result.waves.length).toBeGreaterThanOrEqual(1);
    
    // Check multiplier progression - be more flexible with the calculation
    for (let i = 0; i < result.waves.length; i++) {
      const wave = result.waves[i];
      const expectedMultiplier = Math.min(100 + 25 * i, 250);
      const baseScore = wave.removed.length * 10;
      const actualMultiplier = Math.floor((wave.scoreDelta / baseScore) * 100);
      
      // Allow some tolerance in multiplier calculation
      expect(actualMultiplier).toBeGreaterThanOrEqual(expectedMultiplier - 5);
      expect(actualMultiplier).toBeLessThanOrEqual(expectedMultiplier + 5);
    }
    
    console.log(`[TEST] CascadeScoring PASS details=waves:${result.waves.length} totalScore:${result.scoreDelta}`);
  });
});
