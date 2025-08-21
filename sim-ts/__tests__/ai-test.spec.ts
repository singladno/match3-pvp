import { describe, expect, it } from 'vitest';
import { AIPlayer } from '../dist/src/ai/ai-player.js';
import { SimRng } from '../dist/src/prng/pcg32.js';
import { makeInitialBoard } from '../dist/src/sim/simulator.js';

describe('AI Player Test', () => {
  it('Should find possible moves on a board', () => {
    const config = { size: { w: 8, h: 8 }, colors: 5 };
    const rng = new SimRng(123n);
    const board = makeInitialBoard(config, rng);
    const ai = new AIPlayer(config);

    const moves = ai.findPossibleMoves(board);
    
    console.log(`[TEST] Found ${moves.length} possible moves`);
    for (let i = 0; i < Math.min(3, moves.length); i++) {
      const move = moves[i];
      console.log(`[TEST]   ${i + 1}. (${move.a.x},${move.a.y})-(${move.b.x},${move.b.y}): ${move.description} (score: ${move.score})`);
    }

    expect(moves.length).toBeGreaterThan(0);
  });

  it('Should find best move', () => {
    const config = { size: { w: 8, h: 8 }, colors: 5 };
    const rng = new SimRng(123n);
    const board = makeInitialBoard(config, rng);
    const ai = new AIPlayer(config);

    const bestMove = ai.findBestMove(board);
    
    if (bestMove) {
      console.log(`[TEST] Best move: (${bestMove.a.x},${bestMove.a.y})-(${bestMove.b.x},${bestMove.b.y}): ${bestMove.description} (score: ${bestMove.score})`);
      expect(bestMove.score).toBeGreaterThan(0);
    } else {
      console.log(`[TEST] No valid moves found`);
    }
  });

  it('Should make random move', () => {
    const config = { size: { w: 8, h: 8 }, colors: 5 };
    const rng = new SimRng(123n);
    const board = makeInitialBoard(config, rng);
    const ai = new AIPlayer(config);

    const randomMove = ai.makeRandomMove(board);
    
    if (randomMove) {
      console.log(`[TEST] Random move: (${randomMove.a.x},${randomMove.a.y})-(${randomMove.b.x},${randomMove.b.y}): ${randomMove.description} (score: ${randomMove.score})`);
      expect(randomMove.score).toBeGreaterThan(0);
    } else {
      console.log(`[TEST] No valid moves found for random move`);
    }
  });
});
