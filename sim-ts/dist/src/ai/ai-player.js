import { findMatches } from "../sim/matches.js";
import { isAdjacent } from "../sim/simulator.js";
export class AIPlayer {
    constructor(config) {
        this.config = config;
    }
    // Find all possible moves on the board
    findPossibleMoves(board) {
        const moves = [];
        const { w, h } = this.config.size;
        // Check all adjacent pairs
        for (let y = 0; y < h; y++) {
            for (let x = 0; x < w; x++) {
                // Check right neighbor
                if (x + 1 < w) {
                    const move = this.evaluateMove(board, { x, y }, { x: x + 1, y });
                    if (move)
                        moves.push(move);
                }
                // Check bottom neighbor
                if (y + 1 < h) {
                    const move = this.evaluateMove(board, { x, y }, { x, y: y + 1 });
                    if (move)
                        moves.push(move);
                }
            }
        }
        return moves;
    }
    // Evaluate a specific move
    evaluateMove(board, a, b) {
        if (!isAdjacent(a, b))
            return null;
        // Create a copy of the board and make the swap
        const boardCopy = board.map(row => row.map(cell => ({ ...cell })));
        const temp = boardCopy[a.y][a.x];
        boardCopy[a.y][a.x] = boardCopy[b.y][b.x];
        boardCopy[b.y][b.x] = temp;
        // Check for matches
        const matches = findMatches(boardCopy, this.config.size);
        if (matches.length === 0)
            return null;
        // Calculate score based on matches
        let totalScore = 0;
        let totalTiles = 0;
        let specials = 0;
        for (const match of matches) {
            totalTiles += match.cells.length;
            totalScore += match.cells.length * 10; // Base score per tile
            // Bonus for longer matches
            if (match.cells.length >= 4)
                specials++;
            if (match.cells.length >= 5)
                specials += 2;
        }
        // Bonus for multiple matches
        if (matches.length > 1) {
            totalScore *= matches.length;
        }
        let description = `Match ${totalTiles} tiles`;
        if (matches.length > 1)
            description += ` (${matches.length} groups)`;
        if (specials > 0)
            description += ` +${specials} specials`;
        return {
            a,
            b,
            score: totalScore,
            description
        };
    }
    // Find the best move
    findBestMove(board) {
        const moves = this.findPossibleMoves(board);
        if (moves.length === 0)
            return null;
        // Sort by score (highest first)
        moves.sort((a, b) => b.score - a.score);
        console.log(`[AI] Found ${moves.length} possible moves:`);
        for (let i = 0; i < Math.min(5, moves.length); i++) {
            const move = moves[i];
            console.log(`[AI]   ${i + 1}. (${move.a.x},${move.a.y})-(${move.b.x},${move.b.y}): ${move.description} (score: ${move.score})`);
        }
        return moves[0];
    }
    // Make a random valid move
    makeRandomMove(board) {
        const moves = this.findPossibleMoves(board);
        if (moves.length === 0)
            return null;
        // Pick a random move from top 3 (if available)
        const topMoves = moves.slice(0, Math.min(3, moves.length));
        const randomIndex = Math.floor(Math.random() * topMoves.length);
        const move = topMoves[randomIndex];
        console.log(`[AI] Random move: (${move.a.x},${move.a.y})-(${move.b.x},${move.b.y}): ${move.description}`);
        return move;
    }
}
