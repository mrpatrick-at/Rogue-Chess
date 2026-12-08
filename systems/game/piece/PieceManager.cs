using Godot;
using Godot.Collections;
using System;

using Chess.systems.math;
using Chess.systems.game.enums;
using System.Numerics;
using System.Collections.Generic;

namespace Chess.systems.game.piece;
public static partial class PieceManager {
    // --- Private Vars ---
    // --- Public Funcs ---
    public static PieceId GetPieceId(int TileId, ulong[] Bitboard) {
        // Returns the Type of Piece on the requested Tile. (Returns -1 if no Piece)
        ulong Bitmask = Bitmath.GetBitmask(TileId);
        for (int i = 0; i < 12; i++) {
            if ((Bitboard[i] & Bitmask) != 0) {
                return (PieceId)i;
            }
        }

        return PieceId.None;
    }
    public static ulong[] SplitPieceUlongintoBitmasks(ulong PieceUlong) {
        // Converts a Piece Ulong to an int[] of Positions
        List<ulong> PieceBitmasks = new();

        ulong Pieces = PieceUlong;

        while (Pieces != 0) {
            int pos = BitOperations.TrailingZeroCount(Pieces);

            ulong Bitmask = 1UL << pos;
            PieceBitmasks.Add(Bitmask);

            Pieces &= ~Bitmask;
        }

        return PieceBitmasks.ToArray();
    }
    public static PieceType GetPieceType(PieceId pieceId) {
        return (PieceType)((int)pieceId % 6);
    }
    public static TeamColor GetPieceColor(PieceId pieceId) {
        return (TeamColor)((int)pieceId / 6);
    }
    public static bool IsPiece(PieceId pieceId) {
        if ((int)pieceId == -1) {
            return false;
        }
        return true;
    }
    public static bool IsEnemy(PieceId pieceId, TeamColor TurnColor) {
        TeamColor PieceColor = GetPieceColor(pieceId);

        if (PieceColor == TurnColor) {
            return false;
        }

        return true;
    }

    // --- Private Funcs ---
}
