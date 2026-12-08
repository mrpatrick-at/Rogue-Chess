// SelectedPiece.cs

using Chess.systems.game.enums;

namespace Chess.systems.game.data.structs;
public struct SelectedPiece(int piecePos, PieceId pieceId, PieceType pieceType, ulong moves, ulong bitMask) {
    public int Pos = piecePos;
    public PieceId Id = pieceId;
    public PieceType Type = pieceType;
    public ulong Moves = moves;
    public ulong BitMask = bitMask;
}
