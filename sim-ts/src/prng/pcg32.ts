export class PCG32 {
  private state: bigint;
  private inc: bigint;
  constructor(seed: bigint, seq: bigint = 54n) {
    this.state = 0n; 
    this.inc = (seq << 1n) | 1n; 
    this.nextU32(); 
    this.state += seed; 
    this.nextU32();
  }
  nextU32(): number { // 0..2^32-1
    const old = this.state;
    this.state = old * 6364136223846793005n + this.inc;
    const xorshifted = Number(((old >> 18n) ^ old) >> 27n);
    const rot = Number(old >> 59n) & 31;
    return ((xorshifted >>> rot) | (xorshifted << ((-rot) & 31))) >>> 0;
  }
  nextFloat01(): number { return this.nextU32() / 0x1_0000_0000; }
}

// Simple RNG for testing
class SimpleRng {
  private state: number;
  constructor(seed: number) {
    this.state = seed;
  }
  nextU32(): number {
    this.state = (this.state * 1103515245 + 12345) >>> 0;
    return this.state;
  }
}

export class SimRng {
  private pcg: PCG32;
  private simple: SimpleRng;
  private _step = 0;
  private useSimple = true; // Use simple RNG for now
  constructor(seed64: bigint) { 
    this.pcg = new PCG32(seed64); 
    this.simple = new SimpleRng(Number(seed64 & 0xFFFFFFFFn));
  }
  nextU32(): number { 
    this._step++; 
    return this.useSimple ? this.simple.nextU32() : this.pcg.nextU32(); 
  }
  nextBound(bound: number): number {
    return this.nextU32() % bound;
  }
  color(colors: number): number { return this.nextBound(colors); }
  get step() { return this._step; }
}