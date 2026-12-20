// GameData.cs

using Chess.systems.game.data;
using Chess.systems.game.piece;
using Chess.systems.game.enums;

namespace Chess.systems.game.structs;

public struct GameData() {
    // Data kept between Moves

    // --- Bitboards ---
    public ulong[] Bitboard = DataManager.ResetPieces(); // Current Positions of all Pieces
    // --- Move Data ---
    private readonly (ulong[] PieceMoves, ulong ThreatenedTiles) MoveData => MoveManager.MakeAllMoves(Bitboard, TurnColor, AllOccupations, WhiteOccupations, BlackOccupations, EnPassantBitboard, CastlingBitboard);
    public readonly ulong[] PieceMoves => MoveData.PieceMoves; // Moves for all Pieces
    public readonly ulong ThreatenedTiles => MoveData.ThreatenedTiles; // Tiles Threatened by Enemy Pieces
    public ulong EnPassantBitboard = 0UL; // Contains Bits switched for En-Passantable Pawns
    public ulong CastlingBitboard = 10448351135499550865UL; // Contains Bits switched for unmoved Rooks and Kings
    // --- Occupation Boards --- (1 Bit for each Tile)
    public readonly ulong AllOccupations => WhiteOccupations | BlackOccupations; // Tiles Occupied Pieces of any Color
    public readonly ulong WhiteOccupations => DataManager.MakeOccupationBoard(TeamColor.White, Bitboard); // Tiles Occupied by White Pieces
    public readonly ulong BlackOccupations => DataManager.MakeOccupationBoard(TeamColor.Black, Bitboard); // Tiles Occupied by Black Pieces
    // --- GameState Vars ---
    public int TurnCount = 0; // The Amount of Turns Played
    public readonly TeamColor TurnColor => (TeamColor)(TurnCount & 1); // Whose Turn it currently is
    public readonly bool InCheck => (Bitboard[5 + 6 * (int)TurnColor] & ThreatenedTiles) != 0; // Is The Currently Playing Team is in Check?
}
