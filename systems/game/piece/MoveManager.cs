using Godot;
using Godot.Collections;
using System;

using Chess.systems.math;
using Chess.systems.game.consts;
using Chess.systems.game.board;
using Chess.systems.game.enums;
using System.Numerics;

namespace Chess.systems.game.piece;
public static partial class MoveManager {
    // --- Private Vars ---
    private static readonly ulong[] KingMoves = PreCalcKingMoves();
    private static readonly ulong[] KnightMoves = PreCalcKnightMoves();
    private static readonly Func<ulong, int, ulong>[] StraightShiftDirections = [
        (bitMask, x) => bitMask >> x, // left
        (bitMask, x) => bitMask << x, // right
        (bitMask, x) => bitMask >> (x << 3), // up
        (bitMask, x) => bitMask << (x << 3), // down
    ];
    private static readonly Func<ulong, int, ulong>[] DiagonalShiftDirections = [
        (bitMask, x) => bitMask >> ((x << 3) + x), // up-left
        (bitMask, x) => bitMask << ((x << 3) - x), // down-left
        (bitMask, x) => bitMask >> ((x << 3) - x), // up-right
        (bitMask, x) => bitMask << ((x << 3) + x), // down-right
    ];
    // --- Public Funcs ---
    public static (ulong[], ulong) MakeAllMoves(ulong[] Bitboard, TeamColor TurnColor, ulong OccupationBitboard, ulong WhiteBitboard, ulong BlackBitboard) {
        // Calcs valid Moves and Tiles the Enemy is threatening
        ulong ThreatenedTiles = new();

        ulong FriendlyBitboard = TurnColor == TeamColor.White ? WhiteBitboard : BlackBitboard;
        ulong EnemyBitboard = OccupationBitboard & ~FriendlyBitboard;

        TeamColor EnemyColor = TurnColor == TeamColor.White ? TeamColor.Black : TeamColor.White;

        // Make Enemy Moves
        ulong[] EnemyMoves = MakeTeamMoves(Bitboard, EnemyColor, OccupationBitboard, 0UL, ~0UL, 0, true);
        for (int i = 0; i < EnemyMoves.Length; i++) {
            ThreatenedTiles |= EnemyMoves[i];
        }

        // Make Friendly Moves
        ulong[] Moves = MakeTeamMoves(Bitboard, TurnColor, OccupationBitboard, FriendlyBitboard, EnemyBitboard, ThreatenedTiles, false);

        // Check if King is in Check
        ulong KingBitmask = Bitboard[5 + 6 * (int)TurnColor];
        bool InCheck = (KingBitmask & ThreatenedTiles) != 0;

        if (InCheck) {
            // Only allow moves that Break Check
            int KingPos = BitOperations.TrailingZeroCount(KingBitmask);
            ulong CheckBreaks = MakeCheckBreaks(KingPos, KingBitmask, Bitboard, TurnColor, OccupationBitboard, EnemyBitboard, ThreatenedTiles);

            for (int i = 0; i < Moves.Length; i++) {
                if (i == KingPos) {
                    continue;
                }
                Moves[i] &= CheckBreaks;
            }
        }

        return (Moves, ThreatenedTiles);
    }

    // --- Private Funcs ---
    private static ulong[] MakeTeamMoves(ulong[] Bitboard, TeamColor PieceColor, ulong OccupationBitboard, ulong FriendlyBitboard, ulong EnemyBitboard, ulong ThreatenedTiles, bool IsEnemy) {
        // Make Moves for all Pieces of the requested Team
        ulong[] TeamMoves = new ulong[64];

        for (int i = 0; i < 6; i++) {
            // Loop thru every Type of Piece

            int PieceType = i + 6 * (int)PieceColor;
            ulong PieceUlong = Bitboard[PieceType];

            if (PieceUlong == 0) {
                // No Pieces of this Type
                continue;
            }

            MoveType MoveType = PieceManager.GetMoveType((PieceId)PieceType);

            ulong[] PieceBitmasks = PieceManager.SplitPieceUlongintoBitmasks(PieceUlong);

            foreach (ulong Bitmask in PieceBitmasks) {
                // Loop for every Piece of this Type
                int PiecePos = BitOperations.TrailingZeroCount(Bitmask);

                ulong PieceMoves = MoveType switch {
                    MoveType.Pawn =>
                        MakePawnMoves(Bitmask, PieceColor, OccupationBitboard, EnemyBitboard, IsEnemy),
                    MoveType.Knight =>
                        KnightMoves[PiecePos],
                    MoveType.Rook =>
                        MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Rook, false),
                    MoveType.Bishop =>
                        MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Bishop, false),
                    MoveType.Queen =>
                        MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Rook, false)
                        | MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Bishop, false),
                    MoveType.King =>
                        KingMoves[PiecePos] & ~ThreatenedTiles,
                    _ => 0
                };

                PieceMoves &= ~FriendlyBitboard;

                TeamMoves[PiecePos] = PieceMoves;
            }
        }

        return TeamMoves;
    }
    private static ulong MakeCheckBreaks(int PiecePos, ulong Bitmask, ulong[] Bitboard, TeamColor PieceColor, ulong OccupationBitboard, ulong EnemyBitboard, ulong ThreatenedTiles) {
        // Returns all moves that will stop Check.
        ulong checkBreaks = 0UL;

        int enemyColorOffset = 6 * ((int)PieceColor ^ 1);

        // Pawn
        checkBreaks |= MakePawnMoves(Bitmask, PieceColor, OccupationBitboard, EnemyBitboard, true) & Bitboard[enemyColorOffset];

        // Knight
        checkBreaks |= KnightMoves[PiecePos] & Bitboard[enemyColorOffset + 1];

        // Rook type Slide
        checkBreaks |= MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Rook, true);

        // Bishop type Slide
        checkBreaks |= MakeSlideMoves(Bitmask, OccupationBitboard, EnemyBitboard, SlideType.Bishop, true);

        // King
        // checkBreaks |= KnightMoves[PiecePos] & Bitboard[enemyColorOffset + 5];

        return checkBreaks;
    }
    // * Individual Move Types
    private static ulong MakePawnMoves(ulong Bitmask, TeamColor PieceColor, ulong OccupationBitboard, ulong EnemyBitboard, bool OnlyCaptures) {
        ulong Moves;
        ulong CaptureMask;

        ulong NotLeftBorderPawns = Bitmask & ~72340172838076673UL;
        ulong NotRightBorderPawns = Bitmask & ~9259542123273814144UL;
        ulong NeighborMask = (NotLeftBorderPawns << 1 | NotRightBorderPawns >> 1) & EnemyBitboard;

        switch (PieceColor) {
            case TeamColor.White:
                Moves = Bitmask >> 8;
                // Captures
                CaptureMask = NotLeftBorderPawns >> 9;
                CaptureMask |= NotRightBorderPawns >> 7;

                // EnPassant
                Moves |= (NeighborMask >> 8) & ~OccupationBitboard;

                // Initial Double Move
                if ((Bitmask & 71776119061217280) == Bitmask) {
                    // White in Start Pos
                    if ((OccupationBitboard & Bitmask >> 8) == 0) {
                        Moves |= Bitmask >> 16;
                    }
                }
                break;

            default:
                Moves = Bitmask << 8;
                // Captures
                CaptureMask = NotLeftBorderPawns << 7;
                CaptureMask |= NotRightBorderPawns << 9;

                // EnPassant
                Moves |= (NeighborMask << 8) & ~OccupationBitboard;

                // Initial Double Move
                if ((Bitmask & 65280) == Bitmask) {
                    // Black in Start Pos
                    if ((OccupationBitboard & Bitmask << 8) == 0) {
                        Moves |= Bitmask << 16;
                    }
                }
                break;
        }

        if (OnlyCaptures) {
            return CaptureMask;
        }

        Moves &= ~OccupationBitboard;
        Moves |= CaptureMask & EnemyBitboard;

        return Moves;
    }

    private static ulong MakeSlideMoves(ulong Bitmask, ulong occupationBitboard, ulong enemyBitboard, SlideType slideType, bool forCheck) {
        // Makes Sliding type Moves (for Rook, Bishop or Queen)
        ulong Moves = 0UL;

        int PiecePos = BoardManager.GetTileIdFromBitmask(Bitmask);

        int leftTiles = PiecePos % 8; // The Amount of Tiles left of the Piece
        int rightTiles = 7 - leftTiles; // The Amount of Tiles Right of the Piece

        int aboveTiles = PiecePos / 8; // The Amount of Tiles above the Piece
        int belowTiles = 7 - aboveTiles; // The Amount of Tiles below the Piece

        int[] maxShifts;
        Func<ulong, int, ulong>[] shiftDirections;

        if (slideType == SlideType.Rook) {
            // Get Moves for Rook

            maxShifts = [
                leftTiles,
                rightTiles,
                aboveTiles,
                belowTiles
            ];
            shiftDirections = StraightShiftDirections;
        } else {
            // Get Moves for Bishop

            maxShifts = [
                Math.Min(aboveTiles, leftTiles),
                Math.Min(belowTiles, leftTiles),
                Math.Min(aboveTiles, rightTiles),
                Math.Min(belowTiles, rightTiles),
            ];
            shiftDirections = DiagonalShiftDirections;
        }

        for (int x = 0; x < 4; x++) {
            ulong shiftedBitmask = Bitmath.ShiftBitmask(maxShifts[x], Bitmask, occupationBitboard, shiftDirections[x]);

            if (forCheck) {
                if ((shiftedBitmask & enemyBitboard) != 0) {
                    Moves |= shiftedBitmask;
                }
            } else {
                Moves |= shiftedBitmask;
            }
        }

        return Moves;
    }
    // Piece Move Precalc
    private static ulong[] PreCalcKingMoves() {
        ulong[] Moves = new ulong[64];
        for (int i = 0; i < 64; i++) {
            ulong Bitmask = Bitmath.GetBitmask(i);
            if ((Bitmask & 255) == 0) { // can go up
                Moves[i] |= Bitmask >> 8;

                if ((Bitmask & 72340172838076673) == 0) { // can go left
                    Moves[i] |= Bitmask >> 9;
                }
                if ((Bitmask & 9259542123273814144) == 0) { // can go right
                    Moves[i] |= Bitmask >> 7;
                }

            }
            if ((Bitmask & 18374686479671623680) == 0) { // can go down
                Moves[i] |= Bitmask << 8;

                if ((Bitmask & 72340172838076673) == 0) { // can go left
                    Moves[i] |= Bitmask << 7;
                }
                if ((Bitmask & 9259542123273814144) == 0) { // can go right
                    Moves[i] |= Bitmask << 9;
                }

            }
            if ((Bitmask & 72340172838076673) == 0) { // can go left
                Moves[i] |= Bitmask >> 1;
            }
            if ((Bitmask & 9259542123273814144) == 0) { // can go right
                Moves[i] |= Bitmask << 1;
            }

        }
        return Moves;
    }
    private static ulong[] PreCalcKnightMoves() {
        ulong[] Moves = new ulong[64];
        for (int i = 0; i < 64; i++) {
            ulong Bitmask = Bitmath.GetBitmask(i);

            if ((Bitmask & 65535) == 0) { // can go 2 up
                if ((Bitmask & 72340172838076673) == 0) { // can go 1 left
                    Moves[i] |= Bitmask >> 17;
                }
                if ((Bitmask & 9259542123273814144) == 0) { // can go 1 right
                    Moves[i] |= Bitmask >> 15;
                }
            }

            if ((Bitmask & 18446462598732840960) == 0) { // can go 2 down
                if ((Bitmask & 72340172838076673) == 0) { // can go 1 left
                    Moves[i] |= Bitmask << 15;
                }
                if ((Bitmask & 9259542123273814144) == 0) { // can go 1 right
                    Moves[i] |= Bitmask << 17;
                }
            }

            if ((Bitmask & 217020518514230019) == 0) { // can go 2 left
                if ((Bitmask & 255) == 0) { // can go 1 up
                    Moves[i] |= Bitmask >> 10;
                }
                if ((Bitmask & 18374686479671623680) == 0) { // can go 1 down
                    Moves[i] |= Bitmask << 6;
                }
            }

            if ((Bitmask & 13889313184910721216) == 0) { // can go 2 right
                if ((Bitmask & 255) == 0) { // can go 1 up
                    Moves[i] |= Bitmask >> 6;
                }
                if ((Bitmask & 18374686479671623680) == 0) { // can go 1 down
                    Moves[i] |= Bitmask << 10;
                }
            }
        }

        return Moves;
    }
}
