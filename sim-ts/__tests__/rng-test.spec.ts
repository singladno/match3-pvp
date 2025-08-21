import { describe, expect, it } from 'vitest';
import { PCG32, SimRng } from '../dist/src/prng/pcg32.js';

describe('RNG Test', () => {
  it('Should generate different colors', () => {
    const rng = new SimRng(123n);
    
    console.log('Testing RNG with seed 123:');
    const colors = [];
    for (let i = 0; i < 20; i++) {
      const color = rng.color(5);
      colors.push(color);
      console.log(`  color(${5}) = ${color}`);
    }
    
    // Check that we have different colors
    const uniqueColors = new Set(colors);
    expect(uniqueColors.size).toBeGreaterThan(1);
    
    // Check distribution
    const counts = [0, 0, 0, 0, 0];
    for (const color of colors) {
      if (color >= 0 && color < 5) counts[color]++;
    }
    console.log(`Color distribution: [${counts.join(', ')}]`);
    
    // Should have at least 2 different colors
    const nonZeroCounts = counts.filter(c => c > 0);
    expect(nonZeroCounts.length).toBeGreaterThan(1);
  });

  it('Should generate different colors with different seeds', () => {
    const rng1 = new SimRng(123n);
    const rng2 = new SimRng(456n);
    
    const colors1 = [];
    const colors2 = [];
    
    for (let i = 0; i < 10; i++) {
      colors1.push(rng1.color(5));
      colors2.push(rng2.color(5));
    }
    
    console.log(`Seed 123 colors: [${colors1.join(', ')}]`);
    console.log(`Seed 456 colors: [${colors2.join(', ')}]`);
    
    // Should be different sequences
    expect(colors1).not.toEqual(colors2);
  });

  it('Should test PCG32 directly', () => {
    const pcg = new PCG32(123n);
    console.log('Testing PCG32 directly:');
    for (let i = 0; i < 10; i++) {
      const u32 = pcg.nextU32();
      const color = u32 % 5;
      console.log(`  u32=${u32}, color=${color}`);
    }
  });

  it('Should test with random seed', () => {
    const seed = BigInt(Date.now());
    const rng = new SimRng(seed);
    
    console.log(`Testing with random seed ${seed}:`);
    const colors = [];
    for (let i = 0; i < 20; i++) {
      colors.push(rng.color(5));
    }
    
    const counts = [0, 0, 0, 0, 0];
    for (const color of colors) {
      if (color >= 0 && color < 5) counts[color]++;
    }
    console.log(`Color distribution: [${counts.join(', ')}]`);
    
    const uniqueColors = new Set(colors);
    console.log(`Unique colors: ${uniqueColors.size}`);
  });
});
