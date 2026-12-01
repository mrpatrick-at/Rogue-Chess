using Godot;
using Godot.Collections;
using System;

using Chess.systems.renderer;
using Chess.systems.game.consts;
using Chess.systems.game.piece;
using Chess.systems.game.enums;

namespace Chess.systems.math;
public static partial class Bitmath {
    // --- Public Funcs ---
    public static ulong GetBitmask(int TileId) {
        // Gets the Bitmask for a given Index
        return 1UL << TileId;
    }
    public static ulong ShiftBitmask(int maxShift, ulong Bitmask, ulong occupationBitboard, Func<ulong, int, ulong> shiftDirection) {
        // Shifts the given Bitmask into the given Direction till it hits something in the occupationBoard or reaches maxShift.
        ulong shiftedBitmask = 0UL;

        for (int x = 1; x <= maxShift; x++) {
            ulong shift = shiftDirection(Bitmask, x);
            shiftedBitmask |= shift;
            if ((shift & occupationBitboard) != 0) {
                break;
            }
        }

        return shiftedBitmask;
    }
    // --- Private Funcs ---
}
