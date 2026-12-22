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
    public static ulong[] MovePiece(ulong[] Bitboard, SelectedPiece selectedPiece, ulong targetBitmask, PieceId targetPieceId, ulong captureBitMask) {
        // Moves the given Piece to the given Tile

        // Capture Piece
        if (targetPieceId != PieceId.None) {
            Bitboard[(int)targetPieceId] &= ~captureBitMask;
        }

        // Move Piece
        Bitboard[(int)selectedPiece.Id] &= ~selectedPiece.BitMask;
        Bitboard[(int)selectedPiece.Id] |= targetBitmask;

        return Bitboard;
    }
    // * Debug Funcs
    public static string GetPieceString(int pieceType) {
        return Enum.GetName(typeof(PieceType), pieceType);
    }

    // --- Private Funcs ---
}
