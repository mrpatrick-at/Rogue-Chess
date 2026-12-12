using Godot;
using Godot.Collections;
using System;
using System.Numerics;

using Chess.systems.math;
using Chess.systems.renderer;
using Chess.systems.player;
using Chess.systems.player.enums;
using Chess.systems.game.consts;

using Chess.systems.game.structs;

using Chess.systems.game.piece;
using Chess.systems.game.enums;
using Chess.systems.game.tile;
using Vector2 = Godot.Vector2;


namespace Chess.scenes.main;
// --- Enums ---
public partial class Main : Node2D {
    // --- Consts ---
    // --- Exports ---
    // --- Public Vars ---
    // --- Private Vars ---

    // * Selected Piece Vars
    private SelectedPiece selectedPiece = new();
    // * Piece Shader Vars
    private int[] PiecePositions = new int[64];
    private float[] PieceOffsets = new float[64];
    // * Tile Vars
    private int[] TileStates = new int[64];
    // * Gamestate Vars
    private GameState CurrentGameState = GameState.Loading;
    private GameData GameData = new();
    // * Obj Vars
    private Player PlayerObj;
    private Camera2D CamObj;
    private Renderer RendererObj;
    // * Animation Vars
    private float HoverAnimSpeedMod = 10;
    // --- Override Funcs ---
    public override void _Ready() {
        PlayerObj = new() {
            Name = "PlayerObj"
        };
        this.AddChild(PlayerObj);

        PlayerObj.MouseStateChanged += OnMouseStateChanged;

        CamObj = new() {
            Position = Consts.BoardPixelSize / 2,
            // AnchorMode = Camera2D.AnchorModeEnum.FixedTopLeft,
            Zoom = new Vector2(3, 3),
            Name = "CamObj"
        };
        this.AddChild(CamObj);

        RendererObj = new() {
            Name = "RendererObj",
        };
        this.AddChild(RendererObj);

        CurrentGameState = GameState.NoSelection;

        UpdateShaderData();

    }
    public override void _Process(double delta) {
        // Animations
        for (int i = 0; i < PieceOffsets.Length; i++) {

            if (i == selectedPiece.Pos) {
                // Hovered Piece
                PieceOffsets[i] = MathF.Min(PieceOffsets[i] + EasingFuncs.EaseOutCubic((float)delta * HoverAnimSpeedMod), 2F);
                continue;
            }

            // Other Pieces
            PieceOffsets[i] = MathF.Max(PieceOffsets[i] - EasingFuncs.EaseOutCubic((float)delta * HoverAnimSpeedMod), 0F);
        }
        // Update Shader
        RendererObj.UpdatePieceOffsets(PieceOffsets);
    }

    // --- Signal Funcs ---
    public void OnMouseStateChanged(Vector2I MouseBoardPos, Clicktype Clicktype) {

        TileManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Highlighted);

        if (MouseBoardPos == new Vector2I(-1, -1)) {
            // Outside Board
            return;
        }

        int TileId = TileManager.GetTileId(MouseBoardPos);

        switch (Clicktype) {
            case Clicktype.None:
                if (CurrentGameState == GameState.NoSelection) {
                    TileStates[TileId] = (int)TileHighlight.Highlighted;
                }

                selectedPiece.Pos = TileId;
                break;

            case Clicktype.Left:
                TileManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Selected);
                OnLMB(TileId);
                break;

            case Clicktype.Middle:
                OnMMB(TileId);
                break;

            case Clicktype.Right:
                GD.Print("PLAYER- RMB Detected at: ", MouseBoardPos);
                break;
        }

        RendererObj.UpdateTileStates(TileStates);
    }

    // --- Public Funcs ---

    // --- Private Funcs ---
    // * Input Funcs
    private void OnLMB(int TileId) {
        ulong Bitmask = Bitmath.GetBitmask(TileId);

        if (CurrentGameState == GameState.NoSelection) {
            // Try to select Piece

            PieceId pieceId = PieceManager.GetPieceId(TileId, GameData.Bitboard);

            if (!PieceManager.IsPiece(pieceId) || PieceManager.IsEnemy(pieceId, GameData.TurnColor)) {
                // Not a valid Selection
                return;
            }

            SelectPiece(pieceId, TileId, Bitmask);

            // GD.Print("GAMESTATE- Selected Piece with Id: ", pieceId, " on Tile: ", TileId);

            // Highlight Possible Moves
            TileStates[TileId] = (int)TileHighlight.Selected;
            CurrentGameState = GameState.PieceSelected;
        } else {
            // Try to Move Piece
            ulong moveBitmask = Bitmask & selectedPiece.Moves;

            if (moveBitmask != 0) {
                ulong captureBitMask = moveBitmask;

                if (GameData.EnPassantBitboard != 0 && selectedPiece.Type == PieceType.Pawn) {
                    // Check if Move was En Passant
                    ulong enPassantMask = GameData.TurnColor == TeamColor.White ? moveBitmask << 8 : moveBitmask >> 8;

                    if ((enPassantMask & GameData.EnPassantBitboard) != 0) {
                        // Move was En Passant
                        captureBitMask = enPassantMask;
                    }
                }

                PieceId targetPieceId = PieceManager.GetPieceId(BitOperations.TrailingZeroCount(captureBitMask), GameData.Bitboard);

                MovePiece(selectedPiece.Id, selectedPiece.BitMask, moveBitmask, targetPieceId, captureBitMask);

                // En Passant
                GameData.EnPassantBitboard = 0UL;

                if (selectedPiece.Type == PieceType.Pawn) {
                    // selectedPiece is Pawn
                    if ((selectedPiece.BitMask & 71776119061217280UL) != 0 || (selectedPiece.BitMask & 65280UL) != 0) {
                        // selectedPiece was in Starting Pos
                        if ((moveBitmask & 1095216660480UL) != 0 || (moveBitmask & 4278190080UL) != 0) {
                            // Pawn moved 2 Squares. Mark as En Passant-able
                            GameData.EnPassantBitboard = moveBitmask;
                        }
                    }
                } else if (selectedPiece.Type == PieceType.King) {
                    if (GameData.TurnColor == TeamColor.White) {
                        if ((GameData.CastlingBitboard & 1152921504606846976UL) != 0) {
                            // White King hasn't moved before
                            if (captureBitMask == 288230376151711744UL) {
                                // White King castled left
                                MovePiece(PieceId.W_ROOK, 72057594037927936UL, 576460752303423488UL, PieceId.None, 0UL);
                                GD.Print("White King castled left");
                            } else if (captureBitMask == 4611686018427387904) {
                                // White King castled right
                                MovePiece(PieceId.W_ROOK, 9223372036854775808UL, 2305843009213693952UL, PieceId.None, 0UL);
                                GD.Print("White King castled right");
                            }
                        }
                    } else {
                        if ((GameData.CastlingBitboard & 16) != 0) {
                            // Black King hasn't moved before
                            if (captureBitMask == 4) {
                                // Black King castled left
                                MovePiece(PieceId.B_ROOK, 1UL, 8UL, PieceId.None, 0UL);
                                GD.Print("Black King castled left");
                            } else if (captureBitMask == 64) {
                                // Black King castled right
                                MovePiece(PieceId.B_ROOK, 128UL, 32UL, PieceId.None, 0UL);
                                GD.Print("Black King castled right");
                            }
                        }
                    }
                }

                // If Piece in CastlingBitboard, remove it from CastlingBitboard
                GameData.CastlingBitboard &= ~selectedPiece.BitMask;

                // GD.Print("GAMESTATE- Moved Piece with Id: ", pieceId, " to Tile: ", TileId);

                FinishTurn();
            }

            // Unhighlight Possible Moves
            CurrentGameState = GameState.NoSelection;
            TileManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Moves);
        }

        UpdateShaderData();
    }

    private void OnMMB(int TileId) {
        PieceId pieceId = PieceManager.GetPieceId(TileId, GameData.Bitboard);

        GD.Print("DEBUG- Requested Tile: ", TileId, " Piece on Tile: ", pieceId);
    }

    // * Gameplay Funcs
    private void SelectPiece(PieceId pieceId, int tileInt, ulong bitMask) {
        // Selects the Piece on the given Tile

        selectedPiece = new(tileInt, pieceId, PieceManager.GetPieceType(pieceId), GameData.PieceMoves[tileInt], bitMask);
    }
    private void MovePiece(PieceId pieceId, ulong pieceBitMask, ulong targetBitmask, PieceId targetPieceId, ulong captureBitMask) {
        // Moves the given Piece to the given Tile

        // Capture Piece
        if (targetPieceId != PieceId.None) {
            GameData.Bitboard[(int)targetPieceId] &= ~captureBitMask;
        }

        // Move Piece
        GameData.Bitboard[(int)pieceId] &= ~pieceBitMask;
        GameData.Bitboard[(int)pieceId] |= targetBitmask;
    }

    // * Gamestate Funcs
    private void FinishTurn() {
        // "Finishes" the current turn and prepares everything for the Next Turn

        // Update Turn Count and Color

        GameData.TurnCount += 1;

        if (GameData.InCheck) {
            GD.Print("GAMESTATE- ", GameData.TurnColor, "'s King is in Check");
        }
    }

    private void UpdateShaderData() {
        // Updates Data related to the Shader

        if (CurrentGameState == GameState.NoSelection) {
            // Update Piece Array for Shader
            for (int i = 0; i < 64; i++) {
                PieceId pieceId = PieceManager.GetPieceId(i, GameData.Bitboard);

                PiecePositions[i] = (int)pieceId;
            }

            RendererObj.UpdatePiecePosistions(PiecePositions);

        } else if (CurrentGameState == GameState.PieceSelected) {
            for (int i = 0; i < 64; i++) {
                i += BitOperations.TrailingZeroCount(selectedPiece.Moves >> i);
                if (i >= 64) {
                    break;
                }
                TileStates[i] = (int)TileHighlight.Moves;
            }
            RendererObj.UpdateTileStates(TileStates);
        }
    }
}
