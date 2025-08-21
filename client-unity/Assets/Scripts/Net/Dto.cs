using System;

namespace NetDto {
  [Serializable] public class Coord { public int x, y; }
  [Serializable] public class Size { public int w, h; }
  [Serializable] public class Score { public int A; public int B; }

  [Serializable] public class MatchReadyMsg {
    public string you;
    public Size size;
    public int[] boardColors;
    public int[] boardSpecials; // NEW: special tile types
    public int score;
    public string boardHash;
  }

  [Serializable] public class TurnStartMsg {
    public string player;
    public int timeLeft;
  }

  [Serializable] public class MoveResultMsg {
    public bool applied;
    public string by;
    public int score; // FIXED: now int instead of Score object
    public int[] boardColors;
    public Size size;
    public int rngStep;
  }

  [Serializable] public class MovePayload {
    public int[] a;  // [x,y]
    public int[] b;  // [x,y]
  }

  // New message types for match-3 mechanics
  [Serializable] public class SwapResultMsg {
    public bool ok;
    public string reason;
  }

  [Serializable] public class BoardUpdateMsg {
    public int wave;
    public int removed;
    public int[] removedIndices; // NEW: actual indices of removed tiles
    public int specials;
    public int totalScoreDelta;
    public int[] boardColors;
    public int[] boardSpecials; // NEW: special tile types
    public Size size;
    public string hash;
    public Coord aiSwapA; // NEW: AI swap coordinates (only for AI moves)
    public Coord aiSwapB; // NEW: AI swap coordinates (only for AI moves)
  }

  [Serializable] public class MoveSummaryMsg {
    public int waves;
    public int totalRemoved;
    public int totalSpecials;
    public int totalScoreDelta;
    public int[] boardColors;
    public int[] boardSpecials; // NEW: special tile types
    public Size size;
    public string hash;
    public int score; // FIXED: now int instead of Score object
  }

  [Serializable] public class MatchStatusMsg {
    public string status;
  }

  [Serializable] public class Players {
    public string A;
    public string B;
  }

  [Serializable] public class DebugAfterCollapseMsg {
    public bool ok;
    public int removedCount;
    public int[] afterRemove;
    public int[] afterCollapse;
    public Size size;
    public string error;
    public int[] boardColors;
    public int[] boardSpecials; // NEW: special tile types
  }
}
