import * as Colyseus from "colyseus";
import crypto from "node:crypto";

// импорт из собранного пакета симулятора:
// eslint-disable-next-line @typescript-eslint/no-var-requires
const sim = require("sim-ts/dist/src/sim/simulator.js") as any;
const SimRng = require("sim-ts/dist/src/prng/pcg32.js").SimRng;
const makeInitialBoard = sim.makeInitialBoard;
const simulateMove = sim.simulateMove;
const boardHash = require("sim-ts/dist/src/sim/util.js").boardHash;
const AIPlayer = require("sim-ts/dist/src/ai/ai-player.js").AIPlayer;
type Board = any;

// Staged simulation functions (copied from sim-ts to avoid module issues)
function fromColorFlat(arr: number[], W: number, H: number): any {
  const out = Array.from({ length: H }, () => Array.from({ length: W }, () => ({ color: 0 })));
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) out[y][x].color = arr[y * W + x];
  return out;
}

function toColorFlat(b: any): number[] {
  const H = b.length, W = b[0].length, out = new Array(W * H);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) out[y * W + x] = b[y][x].color;
  return out;
}

function applySwap(b: any, a: any, c: any): any {
  const o = b.map((r: any) => r.map((c: any) => ({ ...c })));
  const t = o[a.y][a.x];
  o[a.y][a.x] = o[c.y][c.x];
  o[c.y][c.x] = t;
  return o;
}

function findMatchesAll(b: any): [number, number][][] {
  const H = b.length, W = b[0].length;
  const groups: [number, number][][] = [];
  // horizontal
  for (let y = 0; y < H; y++) {
    let run = 1;
    for (let x = 1; x <= W; x++) {
      if (x < W && b[y][x].color === b[y][x - 1].color) run++;
      else {
        if (run >= 3) {
          const g: [number, number][] = [];
          for (let k = x - run; k < x; k++) g.push([y, k]);
          groups.push(g);
        }
        run = 1;
      }
    }
  }
  // vertical
  for (let x = 0; x < W; x++) {
    let run = 1;
    for (let y = 1; y <= H; y++) {
      if (y < H && b[y][x].color === b[y - 1][x].color) run++;
      else {
        if (run >= 3) {
          const g: [number, number][] = [];
          for (let k = y - run; k < y; k++) g.push([k, x]);
          groups.push(g);
        }
        run = 1;
      }
    }
  }
  return groups;
}

function removeGroups(b: any, groups: [number, number][][]): any {
  const o = b.map((r: any) => r.map((c: any) => ({ ...c })));
  for (const g of groups) for (const [y, x] of g) o[y][x] = { color: -1 };
  return o;
}

function collapse(b: any): any {
  const H = b.length, W = b[0].length;
  const o: Array<Array<any>> = Array.from({ length: H }, () => Array.from({ length: W }, () => ({ color: -1 })));
  for (let x = 0; x < W; x++) {
    let dst = H - 1;
    for (let y = H - 1; y >= 0; y--) {
      if (b[y][x].color >= 0) {
        o[dst][x] = { color: b[y][x].color };
        dst--;
      }
    }
  }
  return o;
}

function simulateOneWaveNoFill(flat: number[], size: any, move: { a: any, b: any }): any {
  const board = fromColorFlat(flat, size.w, size.h);
  const swapped = applySwap(board, move.a, move.b);
  const groups = findMatchesAll(swapped);
  if (groups.length === 0) {
    return { ok: false, removedCount: 0, afterRemove: toColorFlat(swapped), afterCollapse: toColorFlat(swapped), size };
  }
  const removed = removeGroups(swapped, groups);
  const collapsed = collapse(removed);
  const removedCount = groups.reduce((s: number, g: any) => s + g.length, 0);
  return { ok: true, removedCount, afterRemove: toColorFlat(removed), afterCollapse: toColorFlat(collapsed), size };
}

type Seat = "A" | "B";
type Coord = { x: number; y: number };
interface Cfg {
  size: { w: number; h: number };
  colors: number;
}
const cfg: Cfg = { size: { w: 8, h: 8 }, colors: 5 };

function flattenColors(board: Board, size: { w: number; h: number }): number[] {
  const out: number[] = new Array(size.w * size.h);
  for (let y = 0; y < size.h; y++)
    for (let x = 0; x < size.w; x++) {
      out[y * size.w + x] = board[y][x].color | 0;
    }
  return out;
}

function flattenSpecials(board: Board, size: { w: number; h: number }): number[] {
  const out: number[] = new Array(size.w * size.h);
  for (let y = 0; y < size.h; y++)
    for (let x = 0; x < size.w; x++) {
      out[y * size.w + x] = board[y][x].special | 0;
    }
  return out;
}

export class MatchRoom extends Colyseus.Room {
  private seats: { A: Colyseus.Client | null; B: Colyseus.Client | null } = {
    A: null,
    B: null,
  };
  private rng!: any;
  private board!: Board;
  private score = { A: 0, B: 0 };
  private counters = { moves: 0, waves: 0, removed: 0, specials: { row: 0, col: 0, bomb: 0, rainbow: 0 } };
  private aiPlayer!: any;
  private aiEnabled = true;
  private currentTurn: "A" | "B" = "A";

  onCreate() {
    // фикс: всегда инициализируем rng и доску при создании комнаты
    const seed = BigInt("0x" + crypto.randomBytes(8).toString("hex"));
    console.log(`[SRV] Room created seed=${seed.toString(16)} size=${cfg.size.w}x${cfg.size.h} colors=${cfg.colors}`);
    this.rng = new SimRng(seed);
    
    this.board = makeInitialBoard(cfg as any, this.rng);
    
    // Initialize AI player
    this.aiPlayer = new AIPlayer(cfg as any);
    
    const boardColors = flattenColors(this.board, cfg.size);
    const boardSpecials = flattenSpecials(this.board, cfg.size);
    const hash = boardHash(boardColors, cfg.size.w, cfg.size.h);
    console.log(`[SRV] Room created seed=${seed.toString(16)} size=${cfg.size.w}x${cfg.size.h} colors=${cfg.colors} hash=${hash}`);
    
    this.setPatchRate(0); // мы шлём события сами

    this.onMessage('PlayerMove', (client, msg: { a:Coord, b:Coord }) => {
      const seat = this.seatOf(client);
      if (!seat) return;

      // Check if it's the player's turn
      if (seat !== this.currentTurn) {
        console.log(`[SRV] Not ${seat}'s turn, current turn: ${this.currentTurn}`);
        return;
      }

      // Debug: check if board is properly initialized
      if (!this.board || !Array.isArray(this.board)) {
        console.error('Board not initialized properly:', this.board);
        client.send('SwapResult', { ok: false, reason: 'board_not_ready' });
        return;
      }

      const boardColors = flattenColors(this.board, cfg.size);
      const boardSpecials = flattenSpecials(this.board, cfg.size);
      const preHash = boardHash(boardColors, cfg.size.w, cfg.size.h);
      console.log(`[SRV] Swap recv a=(${msg.a.x},${msg.a.y}) b=(${msg.b.x},${msg.b.y}) preHash=${preHash}`);

      // simulator signature: simulateMove(board, cfg, move, rng)
      const out = simulateMove(this.board, cfg as any, { a: msg.a, b: msg.b }, this.rng);
      
      if (!out.applied) {
        console.log(`[SRV] SwapResult ok=false`);
        client.send('SwapResult', { ok: false });
        return;
      }
      
      this.board = out.board;
      this.score[seat] += out.scoreDelta;
      this.counters.moves++;
      this.counters.waves += out.waves.length;
      this.counters.removed += out.waves.reduce((sum: number, w: any) => sum + w.removed.length, 0);
      
      // Count specials
      for (const wave of out.waves) {
        for (const special of wave.createdSpecials) {
          switch (special.special) {
            case 1: this.counters.specials.row++; break;
            case 2: this.counters.specials.col++; break;
            case 3: this.counters.specials.bomb++; break;
            case 4: this.counters.specials.rainbow++; break;
          }
        }
      }

      const finalColors = flattenColors(this.board, cfg.size);
      const finalSpecials = flattenSpecials(this.board, cfg.size);
      const finalHash = boardHash(finalColors, cfg.size.w, cfg.size.h);
      
      // Send wave updates
      for (let i = 0; i < out.waves.length; i++) {
        const wave = out.waves[i];
        const waveColors = flattenColors(this.board, cfg.size);
        const waveSpecials = flattenSpecials(this.board, cfg.size);
        const waveHash = boardHash(waveColors, cfg.size.w, cfg.size.h);
        
        console.log(`[SRV] BoardUpdate wave=${i + 1} removed=${wave.removed.length} specials=${wave.createdSpecials.length} totalScoreDelta=${wave.scoreDelta} hash=${waveHash}`);
        
        // Convert coordinates to flat indices
        const removedIndices = wave.removed.map((coord: any) => coord.y * cfg.size.w + coord.x);
        
        this.broadcast('BoardUpdate', {
          wave: i + 1,
          removed: wave.removed.length,
          removedIndices: removedIndices, // Send the actual indices of removed tiles
          specials: wave.createdSpecials.length,
          totalScoreDelta: wave.scoreDelta,
          boardColors: waveColors,
          boardSpecials: waveSpecials,
          size: cfg.size,
          hash: waveHash
        });
      }
      
      // Send move summary
      const totalRemoved = out.waves.reduce((sum: number, w: any) => sum + w.removed.length, 0);
      const totalSpecials = out.waves.reduce((sum: number, w: any) => sum + w.createdSpecials.length, 0);
      console.log(`[SRV] MoveSummary waves=${out.waves.length} totalRemoved=${totalRemoved} totalSpecials=${totalSpecials} totalScoreDelta=${out.scoreDelta} finalHash=${finalHash}`);
      
      this.broadcast('MoveSummary', {
        waves: out.waves.length,
        totalRemoved,
        totalSpecials,
        totalScoreDelta: out.scoreDelta,
        score: this.score[this.currentTurn],
        boardColors: finalColors,
        boardSpecials: finalSpecials,
        size: cfg.size,
        hash: finalHash
      });
      
      // Log counters
      console.log(`[SRV] Counters moves=${this.counters.moves} waves=${this.counters.waves} removed=${this.counters.removed} specials={row:${this.counters.specials.row}, col:${this.counters.specials.col}, bomb:${this.counters.specials.bomb}, rainbow:${this.counters.specials.rainbow}}`);

      // Switch turns
      this.currentTurn = this.currentTurn === "A" ? "B" : "A";
      console.log(`[SRV] Turn switched to: ${this.currentTurn}`);

      // If AI is enabled and it's AI's turn, make AI move
      if (this.aiEnabled && this.currentTurn === "B") {
        setTimeout(() => this.makeAIMove(), 1000); // 1 second delay
      }
    });

    this.onMessage('DebugMove', (client, msg: { a:{x:number,y:number}, b:{x:number,y:number} }) => {
      try {
        const H = this.board.length, W = this.board[0].length;
        const flat:number[] = [];
        for (let y=0;y<H;y++) for (let x=0;x<W;x++) flat.push(this.board[y][x].color|0);

        // Use the local staged simulation function
        const res = simulateOneWaveNoFill(flat, { w:W, h:H }, { a: msg.a, b: msg.b });

        client.send('DebugAfterCollapse', res);
      } catch (e:any) {
        client.send('DebugAfterCollapse', { ok:false, error: String(e?.message ?? e) });
      }
    });

    this.onMessage('ToggleAI', (client, msg: { enabled: boolean }) => {
      this.aiEnabled = msg.enabled;
      console.log(`[SRV] AI ${this.aiEnabled ? 'enabled' : 'disabled'}`);
      
      // If AI is enabled and it's AI's turn, make AI move
      if (this.aiEnabled && this.currentTurn === "B") {
        setTimeout(() => this.makeAIMove(), 1000);
      }
    });
  }

  onJoin(client: Colyseus.Client) {
    // рассадка
    if (!this.seats.A) this.seats.A = client;
    else if (!this.seats.B) this.seats.B = client;

    const you: Seat = this.seats.A === client ? "A" : "B";

    // КРИТИЧЕСКОЕ: сразу отправить стартовую доску
    const boardColors = flattenColors(this.board, cfg.size);
    const boardSpecials = flattenSpecials(this.board, cfg.size);
    const hash = boardHash(boardColors, cfg.size.w, cfg.size.h);
    console.log(`[SRV] Join seat=${you} send MatchReady size=${cfg.size.w}x${cfg.size.h} hash=${hash}`);
    
    client.send("MatchReady", {
      you,
      size: cfg.size,
      boardColors: boardColors,
      boardSpecials: boardSpecials,
      score: this.score[you],
      boardHash: hash
    });

    // уведомим второго игрока, если уже есть
    this.broadcast("MatchStatus", {
      players: { A: !!this.seats.A, B: !!this.seats.B },
    });
  }

  onLeave(client: Colyseus.Client) {
    if (this.seats.A === client) this.seats.A = null;
    if (this.seats.B === client) this.seats.B = null;
    this.broadcast("MatchEnd", { reason: "leave" });
  }

  private seatOf(c: Colyseus.Client): Seat | undefined {
    if (this.seats.A === c) return "A";
    if (this.seats.B === c) return "B";
    return undefined;
  }

  private makeAIMove() {
    if (!this.aiEnabled || this.currentTurn !== "B") return;

    console.log(`[AI] AI's turn - analyzing board...`);
    
    // Find best move
    const bestMove = this.aiPlayer.findBestMove(this.board);
    
    if (!bestMove) {
      console.log(`[AI] No valid moves found`);
      // Switch turn back to player
      this.currentTurn = "A";
      return;
    }

    console.log(`[AI] Making move: (${bestMove.a.x},${bestMove.a.y})-(${bestMove.b.x},${bestMove.b.y}): ${bestMove.description}`);

    // Simulate the move
    const out = simulateMove(this.board, cfg as any, { a: bestMove.a, b: bestMove.b }, this.rng);
    
    if (!out.applied) {
      console.log(`[AI] Move failed - no match`);
      this.currentTurn = "A";
      return;
    }

    // Apply the move
    this.board = out.board;
    this.score.B += out.scoreDelta;
    this.counters.moves++;
    this.counters.waves += out.waves.length;
    this.counters.removed += out.waves.reduce((sum: number, w: any) => sum + w.removed.length, 0);
    
    // Count specials
    for (const wave of out.waves) {
      for (const special of wave.createdSpecials) {
        switch (special.special) {
          case 1: this.counters.specials.row++; break;
          case 2: this.counters.specials.col++; break;
          case 3: this.counters.specials.bomb++; break;
          case 4: this.counters.specials.rainbow++; break;
        }
      }
    }

    const finalColors = flattenColors(this.board, cfg.size);
    const finalSpecials = flattenSpecials(this.board, cfg.size);
    const finalHash = boardHash(finalColors, cfg.size.w, cfg.size.h);
    
    // Send wave updates
    for (let i = 0; i < out.waves.length; i++) {
      const wave = out.waves[i];
      const waveColors = flattenColors(this.board, cfg.size);
      const waveSpecials = flattenSpecials(this.board, cfg.size);
      const waveHash = boardHash(waveColors, cfg.size.w, cfg.size.h);

      console.log(
        `[AI] BoardUpdate wave=${i + 1} removed=${
          wave.removed.length
        } specials=${wave.createdSpecials.length} totalScoreDelta=${
          wave.scoreDelta
        } hash=${waveHash}`
      );

      // Convert coordinates to flat indices
      const removedIndices = wave.removed.map(
        (coord: any) => coord.y * cfg.size.w + coord.x
      );

      // Debug logging for removed coordinates
      console.log(
        `[AI] Wave ${i + 1} removed coordinates:`,
        wave.removed.map((c: any) => `(${c.x},${c.y})`)
      );
      console.log(`[AI] Wave ${i + 1} removed indices:`, removedIndices);

      this.broadcast("BoardUpdate", {
        wave: i + 1,
        removed: wave.removed.length,
        removedIndices: removedIndices, // Send the actual indices of removed tiles
        specials: wave.createdSpecials.length,
        totalScoreDelta: wave.scoreDelta,
        boardColors: waveColors,
        boardSpecials: waveSpecials,
        size: cfg.size,
        hash: waveHash,
        // Add AI swap coordinates for the first wave
        aiSwapA: i === 0 ? bestMove.a : null,
        aiSwapB: i === 0 ? bestMove.b : null,
      });
    }
    
    // Send move summary
    const totalRemoved = out.waves.reduce((sum: number, w: any) => sum + w.removed.length, 0);
    const totalSpecials = out.waves.reduce((sum: number, w: any) => sum + w.createdSpecials.length, 0);
    console.log(`[AI] MoveSummary waves=${out.waves.length} totalRemoved=${totalRemoved} totalSpecials=${totalSpecials} totalScoreDelta=${out.scoreDelta} finalHash=${finalHash}`);
    
    this.broadcast('MoveSummary', {
      waves: out.waves.length,
      totalRemoved,
      totalSpecials,
      totalScoreDelta: out.scoreDelta,
      score: this.score.B,
      boardColors: finalColors,
      boardSpecials: finalSpecials,
      size: cfg.size,
      hash: finalHash
    });

    // Switch turns
    this.currentTurn = "A";
    console.log(`[AI] AI move completed, turn switched to: ${this.currentTurn}`);
  }
}
