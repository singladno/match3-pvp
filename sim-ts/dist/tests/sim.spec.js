import { describe, it, expect } from "vitest";
import { SimRng } from "../src/prng/pcg32.js";
import { makeInitialBoard, simulateMove } from "../src/sim/simulator.js";
const cfg = { size: { w: 8, h: 8 }, colors: 5 };
describe("determinism", () => {
    it("same seed → same outcome", () => {
        const rng1 = new SimRng(123456789n);
        const rng2 = new SimRng(123456789n);
        const b1 = makeInitialBoard(cfg, rng1);
        const b2 = makeInitialBoard(cfg, rng2);
        expect(JSON.stringify(b1)).toBe(JSON.stringify(b2));
        const move = { a: { x: 0, y: 0 }, b: { x: 1, y: 0 } };
        const r1 = simulateMove(b1, cfg, move, rng1);
        const r2 = simulateMove(b2, cfg, move, rng2);
        expect(r1.applied).toBe(r2.applied);
        expect(r1.scoreDelta).toBe(r2.scoreDelta);
        expect(r1.rngStep).toBe(r2.rngStep);
    });
});
describe("illegal swap", () => {
    it("non-adjacent -> not applied", () => {
        const rng = new SimRng(42n);
        const b = makeInitialBoard(cfg, rng);
        const r = simulateMove(b, cfg, { a: { x: 0, y: 0 }, b: { x: 2, y: 0 } }, rng);
        expect(r.applied).toBe(false);
    });
});
describe("basic cascade runs", () => {
    it("runs without throwing", () => {
        const rng = new SimRng(777n);
        const b = makeInitialBoard(cfg, rng);
        const r = simulateMove(b, cfg, { a: { x: 0, y: 0 }, b: { x: 1, y: 0 } }, rng);
        expect(typeof r.scoreDelta).toBe("number");
        expect(r.board.length).toBe(8);
    });
});
