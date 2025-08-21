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
        let xorshifted = Number(((old >> 18n) ^ old) >> 27n) >>> 0;
        const rot = Number(old >> 59n) & 31;
        return ((xorshifted >>> rot) | (xorshifted << ((-rot) & 31))) >>> 0;
    }
    nextFloat01() { return this.nextU32() / 4294967296; }
}
export class SimRng {
    constructor(seed64) {
        this._step = 0;
        this.pcg = new PCG32(seed64);
    }
    nextU32() { this._step++; return this.pcg.nextU32(); }
    nextBound(bound) {
        const r = this.nextU32() >>> 0;
        return Math.floor((r * bound) / 4294967296);
    }
    color(colors) { return this.nextBound(colors); }
    get step() { return this._step; }
}
