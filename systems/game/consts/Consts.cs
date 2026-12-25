// Consts.cs

using Chess.systems.game.enums;
using Godot;
using Godot.Collections;
using System;

namespace Chess.systems.game.consts;

public readonly struct Consts {
    public static readonly Vector2I BoardSize = new(8, 8); // 9 Cuz Border Takes up 0.5 of a Tile on each Side
    public static readonly Vector2I CellPixelSize = new(32, 32);
    public static readonly Vector2I BoardPixelSize = BoardSize * CellPixelSize;
    // * En Passant
    public readonly struct EnPassantConsts(ulong pawnHomeRow, ulong pawndoubleMoveRow) {
        public readonly ulong PawnHomeRow = pawnHomeRow;
        public readonly ulong PawnDoubleMoveRow = pawndoubleMoveRow;
    }
    public static readonly EnPassantConsts EnPassantWhite = new(
        71776119061217280UL, 1095216660480UL
    );
    public static readonly EnPassantConsts EnPassantBlack = new(
        65280UL, 4278190080UL
    );
    // * Castling
    public readonly struct CastlingConsts(PieceId rookId, ulong king, ulong kingCastleLeft, ulong kingCastleRight, ulong leftRook, ulong leftRookCastle, ulong rightRook, ulong rightRookCastle) {
        public readonly PieceId RookId = rookId;
        public readonly ulong King = king;
        public readonly ulong KingCastleLeft = kingCastleLeft;
        public readonly ulong KingCastleRight = kingCastleRight;
        public readonly ulong LeftRook = leftRook;
        public readonly ulong LeftRookCastle = leftRookCastle;
        public readonly ulong RightRook = rightRook;
        public readonly ulong RightRookCastle = rightRookCastle;
    }
    public static readonly CastlingConsts CastlingWhite = new(
        PieceId.W_ROOK, 1152921504606846976UL, 288230376151711744UL, 4611686018427387904UL, 72057594037927936UL, 576460752303423488UL, 9223372036854775808UL, 2305843009213693952UL
    );
    public static readonly CastlingConsts CastlingBlack = new(
        PieceId.B_ROOK, 16UL, 4UL, 64UL, 1UL, 8UL, 128UL, 32UL
    );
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
