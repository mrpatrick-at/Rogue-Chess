using Godot;
using System;
using System.Collections.Generic;
using System.Numerics;

using Chess.systems.game.consts;
using Chess.systems.game.enums;
using Chess.systems.math;


namespace Chess.systems.game.data;

// enums
public static class DataManager {
    // Handles interaction between most Data

    // --- Consts ---
    // --- Public vars ---
    // --- Private vars ---
    private static readonly PieceId[] W_BACK_ROW =
        [PieceId.W_ROOK, PieceId.W_KNIGHT, PieceId.W_BISHOP, PieceId.W_QUEEN,
        PieceId.W_KING, PieceId.W_BISHOP, PieceId.W_KNIGHT, PieceId.W_ROOK];
    private static readonly PieceId[] B_BACK_ROW =
        [PieceId.B_ROOK, PieceId.B_KNIGHT, PieceId.B_BISHOP, PieceId.B_QUEEN,
        PieceId.B_KING, PieceId.B_BISHOP, PieceId.B_KNIGHT, PieceId.B_ROOK];
    // --- Public Funcs ---
    // * Piece Funcs
    public static PieceType GetPieceType(PieceId pieceId) {
        return (PieceType)((int)pieceId % 6);
    }
    public static TeamColor GetPieceColor(PieceId pieceId) {
        return (TeamColor)((int)pieceId / 6);
    }
    public static bool IsEnemy(PieceId pieceId, TeamColor TurnColor) {
        TeamColor PieceColor = GetPieceColor(pieceId);

        if (PieceColor == TurnColor) {
            return false;
        }

        return true;
    }
    public static PieceId GetPieceId(ulong bitMask, ulong[] bitBoard) {
        // Returns the Type of Piece on the requested Tile. (Returns -1 if no Piece)

        for (int i = 0; i < 12; i++) {
            if ((bitBoard[i] & bitMask) != 0) {
                return (PieceId)i;
            }
        }

        return PieceId.None;
    }

    public static ulong[] SplitPieceUlongintoBitmasks(ulong pieceUlong) {
        // Converts a pieceUlong into an array of bitMasks
        List<ulong> pieceBitmasks = new();

        ulong Pieces = pieceUlong;

        while (Pieces != 0) {
            int pos = BitOperations.TrailingZeroCount(Pieces);

            ulong Bitmask = 1UL << pos;
            pieceBitmasks.Add(Bitmask);

            Pieces &= ~Bitmask;
        }

        return pieceBitmasks.ToArray();
    }

    // * Board Resetting
    public static ulong[] ResetPieces() {
        // Returns a Fresh Bitboard with Starting Piece Positions.
        ulong[] Bitboard = new ulong[12];

        for (int i = 0; i < 64; i++) {
            ulong bitMask = Bitmath.GetBitmask(i);

            PieceId PieceID = CalcPiece(bitMask, i);

            if (PieceID == PieceId.None) {
                // No Piece on Tile
                continue;
            }

            Bitboard[(int)PieceID] |= bitMask;
        }

        return Bitboard;
    }

    public static ulong MakeOccupationBoard(TeamColor Color, ulong[] Bitboard) {
        ulong newOccupationBoard = 0;

        int ColorOffset = 6 * (int)Color;

        for (int i = ColorOffset; i < ColorOffset + 6; i++) {
            newOccupationBoard |= Bitboard[i];
        }

        return newOccupationBoard;
    }
    // --- Private Funcs ---
    private static PieceId CalcPiece(ulong bitMask, int index) {
        // Gives The PieceId for the requested Tile

        if ((bitMask & 65535) != 0) {
            // Is a Black Piece
            if ((bitMask & 255) != 0) {
                // Is a Black non Pawn
                return B_BACK_ROW[index & 7];
            } else {
                // Is a Black Pawn
                return PieceId.B_PAWN;
            }
        } else if ((bitMask & 18446462598732840960) != 0) {
            // Is a White Piece
            if ((bitMask & 18374686479671623680) != 0) {
                // Is a White non Pawn
                return W_BACK_ROW[index & 7];
            } else {
                // Is a White Pawn
                return PieceId.W_PAWN;
            }
        }

        return PieceId.None;
    }
}
