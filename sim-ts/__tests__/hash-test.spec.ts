import { describe, expect, it } from 'vitest';
import { boardHash } from '../dist/src/sim/util.js';

describe('Board Hash Test', () => {
  it('Should generate consistent hash for same board', () => {
    const colors1 = [0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0];
    const colors2 = [0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0];
    
    const hash1 = boardHash(colors1, 4, 4);
    const hash2 = boardHash(colors2, 4, 4);
    
    expect(hash1).toBe(hash2);
    console.log(`[TEST] HashConsistency PASS hash=${hash1}`);
  });

  it('Should generate different hash for different boards', () => {
    const colors1 = [0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0];
    const colors2 = [1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1];
    
    const hash1 = boardHash(colors1, 4, 4);
    const hash2 = boardHash(colors2, 4, 4);
    
    expect(hash1).not.toBe(hash2);
    console.log(`[TEST] HashDifferent PASS hash1=${hash1} hash2=${hash2}`);
  });

  it('Should handle 8x8 board', () => {
    const colors = Array.from({length: 64}, (_, i) => i % 5);
    const hash = boardHash(colors, 8, 8);
    
    expect(hash).toMatch(/^[0-9a-f]{8}$/);
    console.log(`[TEST] Hash8x8 PASS hash=${hash}`);
  });
});
