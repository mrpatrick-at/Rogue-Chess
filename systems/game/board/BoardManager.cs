using Godot;
using System;
using System.Numerics;

using Chess.systems.game.consts;
using Chess.systems.game.enums;
using Chess.systems.math;
using Chess.systems.game.structs;

namespace Chess.systems.game.board;

// enums
public static class BoardManager {
    // Handles the visual Board

    // --- Consts ---
    // --- Public vars ---
    // --- Private vars ---
    // --- Public Funcs ---
    // --- Public Funcs ---
    // * Piece Movement

    public static ulong[] MovePiece(ulong[] Bitboard, PieceId pieceId, PieceId afterMovePieceId, ulong pieceBitMask, ulong moveBitmask, PieceId targetPieceId, ulong targetBitmask) {
        // Captures the targetPiece, then Moves the selectedPiece to the given Tile

        // Capture Piece
        if (targetPieceId != PieceId.None) {
            Bitboard[(int)targetPieceId] &= ~targetBitmask;
        }

        // Move Piece
        Bitboard[(int)pieceId] &= ~pieceBitMask;
        Bitboard[(int)afterMovePieceId] |= moveBitmask;

        return Bitboard;
    }
    // * Debug Funcs
    public static string GetPieceString(int pieceType) {
        return Enum.GetName(typeof(PieceType), pieceType);
    }

    // --- Private Funcs ---
}
