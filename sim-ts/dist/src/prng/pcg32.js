export class PCG32 {
    constructor(seed, seq = 54n) {
        this.state = 0n;
        this.inc = (seq << 1n) | 1n;
        this.nextU32();
        this.state += seed;
        this.nextU32();
    }
    nextU32() {
        const old = this.state;
        this.state = old * 6364136223846793005n + this.inc;
        const xorshifted = Number(((old >> 18n) ^ old) >> 27n);
        const rot = Number(old >> 59n) & 31;
        return ((xorshifted >>> rot) | (xorshifted << ((-rot) & 31))) >>> 0;
    }
    nextFloat01() { return this.nextU32() / 4294967296; }
}
// Simple RNG for testing
class SimpleRng {
    constructor(seed) {
        this.state = seed;
    }
    nextU32() {
        this.state = (this.state * 1103515245 + 12345) >>> 0;
        return this.state;
    }
}
export class SimRng {
    constructor(seed64) {
        this._step = 0;
        this.useSimple = true; // Use simple RNG for now
        this.pcg = new PCG32(seed64);
        this.simple = new SimpleRng(Number(seed64 & 0xffffffffn));
    }
    nextU32() {
        this._step++;
        return this.useSimple ? this.simple.nextU32() : this.pcg.nextU32();
    }
    nextBound(bound) {
        return this.nextU32() % bound;
    }
    color(colors) { return this.nextBound(colors); }
    get step() { return this._step; }
}
