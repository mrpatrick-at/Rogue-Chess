using Godot;
using Godot.Collections;
using System;
using System.Numerics;

namespace Chess.systems.math;

public static partial class Bitmath {
    // --- Public Funcs ---
    public static int[] ConvertUlongIntoIntArray(ulong BitBoard, int TargetValue) {
        int[] tileStates = new int[64];

        ulong cloneBitBoard = BitBoard;

        while (cloneBitBoard != 0) {
            int k = BitOperations.TrailingZeroCount(cloneBitBoard);
            tileStates[k] = TargetValue;

            // Remove the least significant set bit
            cloneBitBoard &= cloneBitBoard - 1;
        }

        return tileStates;
    }
    public static ulong GetBitmask(int tileId) {
        // Gets the Bitmask for a given Index
        return 1UL << tileId;
    }
    public static int GetTileIdFromBitmask(ulong Bitmask) {
        return BitOperations.TrailingZeroCount(Bitmask);
    }
    public static ulong ShiftBitmask(ulong Bitmask, ulong occupationBitboard, ulong boardEdge, Func<ulong, int, ulong> shiftDirection) {
        // Shifts the given Bitmask into the given Direction till it hits something in the occupationBoard or reaches maxShift.
        ulong shiftedBitmask = 0UL;
        int x = 1;

        while (true) {
            ulong shift = shiftDirection(Bitmask, x);
            shiftedBitmask |= shift;

            if ((shift & occupationBitboard) != 0) {
                // Hit a Piece
                break;
            }

            if ((shift & boardEdge) != 0) {
                // Hit Edge of Board
                break;
            }

            x++;
        }

        return shiftedBitmask;
    }
    // --- Private Funcs ---
}
