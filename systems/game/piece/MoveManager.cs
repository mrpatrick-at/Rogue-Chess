using Godot;
using Godot.Collections;
using System;
using System.Linq;
using System.Numerics;


using Chess.systems.math;
using Chess.systems.game.consts;
using Chess.systems.game.data;
using Chess.systems.game.enums;



namespace Chess.systems.game.piece;

public static partial class MoveManager {
    // Handles everything needed to generate Piece moves

    // --- Private Vars ---
    private static readonly ulong[] KingMoves = PreCalcKingMoves();
    private static readonly ulong[] KnightMoves = PreCalcKnightMoves();
    private static readonly ulong[][] BoardEdges = [
        [ // Rook
            72340172838076673, // left
            9259542123273814144, // right
            255, // top
            18374686479671623680 // bottom
        ],
        [ // Bishop
            72340172838076927, // top-left
            18374969058471772417, // bottom-left
            9259542123273814271, // top-right
            18410856566090662016 // bottom-right
        ]
    ];
    private static readonly Func<ulong, int, ulong>[][] ShiftDirections = [
        [ // Straight Shifts
        (bitMask, x) => bitMask >> x, // left
        (bitMask, x) => bitMask << x, // right
        (bitMask, x) => bitMask >> (x << 3), // up
        (bitMask, x) => bitMask << (x << 3), // down
        ],
        [ // Diagonal Shifts
        (bitMask, x) => bitMask >> ((x << 3) + x), // up-left
        (bitMask, x) => bitMask << ((x << 3) - x), // down-left
        (bitMask, x) => bitMask >> ((x << 3) - x), // up-right
        (bitMask, x) => bitMask << ((x << 3) + x), // down-right
        ],
    ];
    // --- Public Funcs ---
    public static (ulong[], ulong) MakeAllMoves(ulong[] bitboard, TeamColor TurnColor, ulong occupationBitboard, ulong WhiteBitboard, ulong BlackBitboard, ulong enPassantBitboard, ulong castlingBitboard) {
        // Calcs valid Moves and Tiles the Enemy is threatening
        ulong threatenedTiles = new();

        ulong friendlyBitboard = TurnColor == TeamColor.White ? WhiteBitboard : BlackBitboard;
        ulong enemyBitboard = occupationBitboard & ~friendlyBitboard;

        TeamColor EnemyColor = TurnColor == TeamColor.White ? TeamColor.Black : TeamColor.White;

        // Make Enemy Moves
        ulong[] EnemyMoves = MakeTeamMoves(bitboard, EnemyColor, occupationBitboard, 0UL, ~0UL, 0UL, 0UL, 0UL, true);
        for (int i = 0; i < EnemyMoves.Length; i++) {
            threatenedTiles |= EnemyMoves[i];
        }

        // Make Friendly Moves
        ulong[] Moves = MakeTeamMoves(bitboard, TurnColor, occupationBitboard, friendlyBitboard, enemyBitboard, threatenedTiles, enPassantBitboard, castlingBitboard, false);

        // Check King Safety
        ulong kingBitmask = bitboard[5 + 6 * (int)TurnColor];
        // bool inCheck = (kingBitmask & threatenedTiles) != 0;
        int kingPos = BitOperations.TrailingZeroCount(kingBitmask);

        ulong pinsAndCheckBreaks = MakePinsAndCheckBreaks(kingPos, kingBitmask, bitboard, TurnColor, occupationBitboard, enemyBitboard, friendlyBitboard);

        // Pin Pieces
        for (int i = 0; i < Moves.Length; i++) {
            if (((1UL << i) & pinsAndCheckBreaks) != 0) {
                // Piece Pinned
                Moves[i] = 0Ul;
            }
        }

        // If Check, act on Check
        bool inCheck = (pinsAndCheckBreaks & ~friendlyBitboard) != 0;

        if (inCheck) {
            // Only allow moves that Break Check

            for (int i = 0; i < Moves.Length; i++) {
                if (i == kingPos) {
                    continue;
                }
                Moves[i] &= pinsAndCheckBreaks;
            }
        }

        return (Moves, threatenedTiles);
    }

    // --- Private Funcs ---
    private static ulong[] MakeTeamMoves(ulong[] bitboard, TeamColor pieceColor, ulong occupationBitboard, ulong friendlyBitboard, ulong enemyBitboard, ulong threatenedTiles, ulong enPassantBitboard, ulong castlingBitboard, bool isEnemy) {
        // Make Moves for all Pieces of the requested Team
        ulong[] teamMoves = new ulong[64];

        for (int i = 0; i < 6; i++) {
            // Loop thru every Type of Piece

            int pieceId = i + 6 * (int)pieceColor;
            ulong pieceUlong = bitboard[pieceId];

            if (pieceUlong == 0) {
                // No Pieces of this Type
                continue;
            }

            PieceType pieceType = DataManager.GetPieceType((PieceId)pieceId);

            ulong[] pieceBitmasks = DataManager.SplitPieceUlongintoBitmasks(pieceUlong);

            foreach (ulong bitMask in pieceBitmasks) {
                // Loop for every Piece of this Type
                int piecePos = BitOperations.TrailingZeroCount(bitMask);

                ulong pieceMoves = pieceType switch {
                    PieceType.Pawn =>
                        MakePawnMoves(bitMask, pieceColor, occupationBitboard, enemyBitboard, enPassantBitboard, isEnemy),
                    PieceType.Knight =>
                        KnightMoves[piecePos],
                    PieceType.Rook =>
                        MakeSlideMoves(bitMask, occupationBitboard, SlideType.Rook),
                    PieceType.Bishop =>
                        MakeSlideMoves(bitMask, occupationBitboard, SlideType.Bishop),
                    PieceType.Queen =>
                        MakeSlideMoves(bitMask, occupationBitboard, SlideType.Rook)
                        | MakeSlideMoves(bitMask, occupationBitboard, SlideType.Bishop),
                    PieceType.King =>
                        MakeKingMoves(bitMask, piecePos, occupationBitboard, threatenedTiles, castlingBitboard, pieceColor),
                    _ => 0
                };

                pieceMoves &= ~friendlyBitboard;

                teamMoves[piecePos] = pieceMoves;
            }
        }

        return teamMoves;
    }
    // * King Safety
    private static ulong MakePinsAndCheckBreaks(int kingPos, ulong bitMask, ulong[] bitboard, TeamColor pieceColor, ulong occupationBitboard, ulong enemyBitboard, ulong friendlyBitboard) {
        // Returns all moves that will stop Check.
        ulong checkBreaks = 0UL;

        int enemyColorOffset = 6 * ((int)pieceColor ^ 1);

        // Pawn
        checkBreaks |= MakePawnMoves(bitMask, pieceColor, occupationBitboard, enemyBitboard, 0UL, true) & bitboard[enemyColorOffset];

        // Knight
        checkBreaks |= KnightMoves[kingPos] & bitboard[enemyColorOffset + 1];

        // Sliding Moves
        ulong[] enemySlidingPieces = [bitboard[enemyColorOffset + 2] | bitboard[enemyColorOffset + 4], bitboard[enemyColorOffset + 3] | bitboard[enemyColorOffset + 4]];
        checkBreaks |= GetSlidingChecksAndPins(bitMask, enemySlidingPieces, occupationBitboard, friendlyBitboard);

        // Bishop type Slide
        // checkBreaks |= MakeSlideMoves(bitMask, occupationBitboard, bitboard[enemyColorOffset + 3], SlideType.Bishop, true);

        // King
        // checkBreaks |= KingMoves[kingPos] & bitboard[enemyColorOffset + 5];

        return checkBreaks;
    }
    private static ulong GetSlidingChecksAndPins(ulong bitMask, ulong[] enemySlidingPieces, ulong occupationBitboard, ulong friendlyBitboard) {
        // Makes Sliding type Moves (for Rook, Bishop or Queen)
        ulong Moves = 0UL;

        ulong[] boardEdges = [.. BoardEdges[0], .. BoardEdges[1]];
        Func<ulong, int, ulong>[] shiftDirections = [.. ShiftDirections[0], .. ShiftDirections[1]];

        // Make the Moves
        for (int x = 0; x < shiftDirections.Length; x++) {

            if ((bitMask & boardEdges[x]) != 0) {
                // No Tiles in that Direction
                continue;
            }

            ulong shiftedBitmask = Bitmath.ShiftBitmask(bitMask, occupationBitboard, boardEdges[x], shiftDirections[x]);

            // Get Matching Enemy Piece bitMask (Rook, Bishop or Queen)
            ulong enemyMatchingBitboard = enemySlidingPieces[x / 4];

            if ((shiftedBitmask & enemyMatchingBitboard) != 0) {
                // Enemy Piece is Checking King. Add saving Moves
                Moves |= shiftedBitmask;
                continue;
            }

            // Check if Friendly Piece was hit
            ulong pinBitmask = shiftedBitmask & friendlyBitboard;
            if (pinBitmask == 0) {
                // No Friendly Piece Hit
                continue;
            }

            // Friendly Piece Hit. See if Pinned
            ulong pinShiftedBitmask = Bitmath.ShiftBitmask(pinBitmask, occupationBitboard, boardEdges[x], shiftDirections[x]);

            if ((pinShiftedBitmask & enemyMatchingBitboard) != 0) {
                // Piece Pinned.
                // FIX: Being Pinned currently Disalows all Moves including legal ones on the pinline
                Moves |= pinBitmask;
            }
        }
        return Moves;
    }
    // * Individual Move Types
    private static ulong MakePawnMoves(ulong bitMask, TeamColor pieceColor, ulong occupationBitboard, ulong enemyBitboard, ulong enPassantBitboard, bool forKing) {
        ulong Moves;
        ulong CaptureMask;

        ulong leftBorder = BoardEdges[0][0];
        ulong rightBorder = BoardEdges[0][1];

        ulong notLeftBorderPawns = bitMask & ~leftBorder;
        ulong notRightBorderPawns = bitMask & ~rightBorder;

        ulong enPassantMask = (notLeftBorderPawns << 1 | notRightBorderPawns >> 1) & enPassantBitboard;

        if (pieceColor == TeamColor.White) {
            // White Pawn

            // Normal Move
            Moves = (bitMask >> 8) & ~occupationBitboard;

            // Initial Double Move
            if ((bitMask & 71776119061217280) != 0 && Moves != 0) {
                Moves |= (bitMask >> 16) & ~occupationBitboard;
            }

            // Captures
            CaptureMask = notLeftBorderPawns >> 9 | notRightBorderPawns >> 7;

            // EnPassant
            Moves |= enPassantMask >> 8;
        } else {
            // Black Pawn

            // Normal Move
            Moves = (bitMask << 8) & ~occupationBitboard;

            // Initial Double Move
            if ((bitMask & 65280) != 0 && Moves != 0) {
                Moves |= (bitMask << 16) & ~occupationBitboard;
            }

            // Captures
            CaptureMask = notLeftBorderPawns << 7 | notRightBorderPawns << 9;

            // EnPassant
            Moves |= enPassantMask << 8;
        }

        if (forKing) {
            return CaptureMask;
        }

        Moves |= CaptureMask & enemyBitboard;

        return Moves;
    }
    private static ulong MakeSlideMoves(ulong bitMask, ulong occupationBitboard, SlideType slideType) {
        // Makes Sliding type Moves (for Rook, Bishop or Queen)
        ulong Moves = 0UL;

        ulong[] boardEdges = BoardEdges[(int)slideType];
        Func<ulong, int, ulong>[] shiftDirections = ShiftDirections[(int)slideType];
        // (ulong[] boardEdges, Func<ulong, int, ulong>[] shiftDirections) = GetSlideEdgesAndDirection(slideType);

        // Make the Moves
        for (int x = 0; x < boardEdges.Length; x++) {

            if ((bitMask & boardEdges[x]) != 0) {
                // No Tiles in that Direction
                continue;
            }

            ulong shiftedBitmask = Bitmath.ShiftBitmask(bitMask, occupationBitboard, boardEdges[x], shiftDirections[x]);

            Moves |= shiftedBitmask;
        }
        return Moves;
    }
    private static ulong MakeKingMoves(ulong bitMask, int piecePos, ulong occupationBitboard, ulong threatenedTiles, ulong castlingBitboard, TeamColor pieceColor) {
        ulong Moves = KingMoves[piecePos] & ~threatenedTiles;

        if (pieceColor == TeamColor.White) {
            if ((castlingBitboard & 1152921504606846976) != 0) {
                // White King in starting Pos
                if ((castlingBitboard & 72057594037927936) != 0) {
                    // White left Rook in starting Pos
                    if ((occupationBitboard & 1008806316530991104) == 0) {
                        // No Pieces in the way. White can castle left
                        if ((threatenedTiles & 2017612633061982208) == 0) {
                            // No Threat blocking white left castle
                            Moves |= 288230376151711744;
                        }
                    }
                }
                if ((castlingBitboard & 9223372036854775808) != 0) {
                    // White right Rook in starting Pos
                    if ((occupationBitboard & 6917529027641081856) == 0) {
                        // No Pieces in the way. White can castle right
                        if ((threatenedTiles & 8070450532247928832) == 0) {
                            // No Threat blocking white right castle
                            Moves |= 4611686018427387904;
                        }
                    }
                }
            }
        } else {
            if ((castlingBitboard & 16) != 0) {
                // Black King in starting Pos
                if ((castlingBitboard & 1) != 0) {
                    // Black left Rook in starting Pos
                    if ((occupationBitboard & 14) == 0) {
                        // No Pieces in the way. Black can castle left
                        if ((threatenedTiles & 112) == 0) {
                            // No Threat blocking black left Castle
                            Moves |= 4;
                        }
                    }
                }
                if ((castlingBitboard & 128) != 0) {
                    // Black right Rook in starting Pos
                    if ((occupationBitboard & 96) == 0) {
                        // No Pieces in the way
                        if ((threatenedTiles & 28) == 0) {
                            // No Threat blocking black right castle
                            Moves |= 64;
                        }
                    }
                }
            }
        }

        return Moves;
    }
    // * Piece Move Precalc
    private static ulong[] PreCalcKingMoves() {
        ulong[] Moves = new ulong[64];
        for (int i = 0; i < 64; i++) {
            ulong bitMask = Bitmath.GetBitmask(i);
            if ((bitMask & 255) == 0) { // can go up
                Moves[i] |= bitMask >> 8;

                if ((bitMask & 72340172838076673) == 0) { // can go left
                    Moves[i] |= bitMask >> 9;
                }
                if ((bitMask & 9259542123273814144) == 0) { // can go right
                    Moves[i] |= bitMask >> 7;
                }

            }
            if ((bitMask & 18374686479671623680) == 0) { // can go down
                Moves[i] |= bitMask << 8;

                if ((bitMask & 72340172838076673) == 0) { // can go left
                    Moves[i] |= bitMask << 7;
                }
                if ((bitMask & 9259542123273814144) == 0) { // can go right
                    Moves[i] |= bitMask << 9;
                }

            }
            if ((bitMask & 72340172838076673) == 0) { // can go left
                Moves[i] |= bitMask >> 1;
            }
            if ((bitMask & 9259542123273814144) == 0) { // can go right
                Moves[i] |= bitMask << 1;
            }

        }
        return Moves;
    }
    private static ulong[] PreCalcKnightMoves() {
        ulong[] Moves = new ulong[64];
        for (int i = 0; i < 64; i++) {
            ulong bitMask = Bitmath.GetBitmask(i);

            if ((bitMask & 65535) == 0) { // can go 2 up
                if ((bitMask & 72340172838076673) == 0) { // can go 1 left
                    Moves[i] |= bitMask >> 17;
                }
                if ((bitMask & 9259542123273814144) == 0) { // can go 1 right
                    Moves[i] |= bitMask >> 15;
                }
            }

            if ((bitMask & 18446462598732840960) == 0) { // can go 2 down
                if ((bitMask & 72340172838076673) == 0) { // can go 1 left
                    Moves[i] |= bitMask << 15;
                }
                if ((bitMask & 9259542123273814144) == 0) { // can go 1 right
                    Moves[i] |= bitMask << 17;
                }
            }

            if ((bitMask & 217020518514230019) == 0) { // can go 2 left
                if ((bitMask & 255) == 0) { // can go 1 up
                    Moves[i] |= bitMask >> 10;
                }
                if ((bitMask & 18374686479671623680) == 0) { // can go 1 down
                    Moves[i] |= bitMask << 6;
                }
            }

            if ((bitMask & 13889313184910721216) == 0) { // can go 2 right
                if ((bitMask & 255) == 0) { // can go 1 up
                    Moves[i] |= bitMask >> 6;
                }
                if ((bitMask & 18374686479671623680) == 0) { // can go 1 down
                    Moves[i] |= bitMask << 10;
                }
            }
        }

        return Moves;
    }
}
