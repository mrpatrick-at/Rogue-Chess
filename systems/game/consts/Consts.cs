// Consts.cs

using Godot;
using Godot.Collections;
using System;

namespace Chess.systems.game.consts;

public readonly struct Consts {
    public static readonly Vector2I BoardSize = new(8, 8);
    public static readonly Vector2I CellPixelSize = new(32, 32);
    public static readonly Vector2I BoardPixelSize = BoardSize * CellPixelSize;
}
public readonly struct Tile {
    public enum Highlight : int {
        None = 0,
        Hover = 1,
        Move = 2,
        Capture = 3,
        Check = 4,
    }
}
public readonly struct ConstUlongs {
    public readonly struct White {
        public static ulong King = 1152921504606846976UL;
        public static ulong KingCastleLeft = 288230376151711744UL;
        public static ulong KingCastleRight = 4611686018427387904;
    }
    public readonly struct Black {
        public static ulong King = 16UL;
        public static ulong KingCastleLeft = 4UL;
        public static ulong KingCastleRight = 64UL;
    }
}
