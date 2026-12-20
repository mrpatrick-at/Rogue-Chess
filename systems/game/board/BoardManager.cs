using Godot;
using System;
using System.Numerics;

using Chess.systems.game.consts;
using Chess.systems.game.enums;
using Chess.systems.math;

namespace Chess.systems.game.board;

// enums
public static class BoardManager {
    // Handles the visual Board

    // --- Consts ---
    // --- Public vars ---
    // --- Private vars ---
    // --- Public Funcs ---
    // --- Public Funcs ---
    // * Highlighting Funcs
    public static int[] RemoveTileHighlight(int[] TileStates, int TargetState) {
        for (int i = 0; i < TileStates.Length; i++) {
            if (TileStates[i] == TargetState) {
                TileStates[i] = (int)TileHighlight.None;
            }
        }

        return TileStates;
    }

    // * Debug Funcs
    public static string GetPieceString(int pieceType) {
        return Enum.GetName(typeof(PieceType), pieceType);
    }

    // --- Private Funcs ---
}
