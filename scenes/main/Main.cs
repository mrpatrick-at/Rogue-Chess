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

using Chess.systems.game.enums;
using Vector2 = Godot.Vector2;
using Chess.systems.game.board;
using Chess.systems.game.data;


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
    private int HoveredTile = -1; // Currently Dorment
    private int[] TileStates = new int[64];
    // * Gamestate Vars
    private GameState gameState = GameState.Loading;
    private GameData gameData = new();
    private TurnData turnData = new(); // Currently Dorment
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

        gameState = GameState.NoSelection;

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
    public void OnMouseStateChanged(int MouseTileInt, Clicktype Clicktype) {

        BoardManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Highlighted);

        if (MouseTileInt == -1) {
            // Outside Board
            return;
        }

        switch (Clicktype) {
            case Clicktype.None:
                if (gameState == GameState.NoSelection) {
                    TileStates[MouseTileInt] = (int)TileHighlight.Highlighted;
                }

                selectedPiece.Pos = MouseTileInt;
                break;

            case Clicktype.Left:
                BoardManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Selected);
                OnLMB(MouseTileInt);
                break;

            case Clicktype.Middle:
                OnMMB(MouseTileInt);
                break;

            case Clicktype.Right:
                // GD.Print("PLAYER- RMB Detected at: ", MouseBoardPos);
                break;
        }

        RendererObj.UpdateTileStates(TileStates);
    }

    // --- Public Funcs ---

    // --- Private Funcs ---
    // * Input Funcs
    private void OnLMB(int TileId) {
        ulong bitMask = Bitmath.GetBitmask(TileId);

        if (gameState == GameState.NoSelection) {
            // Try to select Piece

            PieceId pieceId = DataManager.GetPieceId(bitMask, gameData.Bitboard);

            if (pieceId == PieceId.None || DataManager.IsEnemy(pieceId, gameData.TurnColor)) {
                // Not a valid Selection
                return;
            }

            SelectPiece(pieceId, TileId, bitMask);

            // GD.Print("GAMESTATE- Selected Piece with Id: ", pieceId, " on Tile: ", TileId);

            // Highlight Possible Moves
            TileStates[TileId] = (int)TileHighlight.Selected;
            gameState = GameState.PieceSelected;
        } else {
            // Try to Move Piece
            ulong moveBitmask = bitMask & selectedPiece.Moves;

            if (moveBitmask != 0) {
                ulong captureBitMask = moveBitmask;

                if (gameData.EnPassantBitboard != 0 && selectedPiece.Type == PieceType.Pawn) {
                    // Check if Move was En Passant
                    ulong enPassantMask = gameData.TurnColor == TeamColor.White ? moveBitmask << 8 : moveBitmask >> 8;

                    if ((enPassantMask & gameData.EnPassantBitboard) != 0) {
                        // Move was En Passant
                        captureBitMask = enPassantMask;
                    }
                }

                PieceId targetPieceId = DataManager.GetPieceId(captureBitMask, gameData.Bitboard);

                MovePiece(selectedPiece.Id, selectedPiece.BitMask, moveBitmask, targetPieceId, captureBitMask);

                // En Passant
                gameData.EnPassantBitboard = 0UL;

                if (selectedPiece.Type == PieceType.Pawn) {
                    // FIX: Add Pawn Promotion
                    if ((selectedPiece.BitMask & 71776119061217280UL) != 0 || (selectedPiece.BitMask & 65280UL) != 0) {
                        // selectedPiece was in Starting Pos
                        if ((moveBitmask & 1095216660480UL) != 0 || (moveBitmask & 4278190080UL) != 0) {
                            // Pawn moved 2 Squares. Mark as En Passant-able
                            gameData.EnPassantBitboard = moveBitmask;
                        }
                    }
                } else if (selectedPiece.Type == PieceType.King) {
                    if (gameData.TurnColor == TeamColor.White) {
                        if ((gameData.CastlingBitboard & 1152921504606846976UL) != 0) {
                            // White King hasn't moved before
                            if (captureBitMask == 288230376151711744UL) {
                                // White King castled left
                                MovePiece(PieceId.W_ROOK, 72057594037927936UL, 576460752303423488UL, PieceId.None, 0UL);
                            } else if (captureBitMask == 4611686018427387904) {
                                // White King castled right
                                MovePiece(PieceId.W_ROOK, 9223372036854775808UL, 2305843009213693952UL, PieceId.None, 0UL);
                            }
                        }
                    } else {
                        if ((gameData.CastlingBitboard & 16) != 0) {
                            // Black King hasn't moved before
                            if (captureBitMask == 4) {
                                // Black King castled left
                                MovePiece(PieceId.B_ROOK, 1UL, 8UL, PieceId.None, 0UL);
                            } else if (captureBitMask == 64) {
                                // Black King castled right
                                MovePiece(PieceId.B_ROOK, 128UL, 32UL, PieceId.None, 0UL);
                            }
                        }
                    }
                }

                // If Piece in CastlingBitboard, remove it from CastlingBitboard
                gameData.CastlingBitboard &= ~selectedPiece.BitMask;

                // GD.Print("GAMESTATE- Moved Piece with Id: ", pieceId, " to Tile: ", TileId);

                FinishTurn();
            }

            // Unhighlight Possible Moves
            gameState = GameState.NoSelection;
            BoardManager.RemoveTileHighlight(TileStates, (int)TileHighlight.Moves);
        }

        UpdateShaderData();
    }

    private void OnMMB(int TileId) {
        PieceId pieceId = DataManager.GetPieceId(Bitmath.GetBitmask(TileId), gameData.Bitboard);

        GD.Print("DEBUG- Requested Tile: ", TileId, " Piece on Tile: ", pieceId);
    }

    // * Gameplay Funcs
    private void SelectPiece(PieceId pieceId, int tileInt, ulong bitMask) {
        // Selects the Piece on the given Tile

        selectedPiece = new(tileInt, pieceId, DataManager.GetPieceType(pieceId), gameData.PieceMoves[tileInt], bitMask);
    }
    private void MovePiece(PieceId pieceId, ulong pieceBitMask, ulong targetBitmask, PieceId targetPieceId, ulong captureBitMask) {
        // Moves the given Piece to the given Tile

        // Capture Piece
        if (targetPieceId != PieceId.None) {
            gameData.Bitboard[(int)targetPieceId] &= ~captureBitMask;
        }

        // Move Piece
        gameData.Bitboard[(int)pieceId] &= ~pieceBitMask;
        gameData.Bitboard[(int)pieceId] |= targetBitmask;
    }

    // * Gamestate Funcs
    private void FinishTurn() {
        // "Finishes" the current turn and prepares everything for the Next Turn

        // Update Turn Count and Color

        gameData.TurnCount += 1;

        if (gameData.InCheck) {
            GD.Print("GAMESTATE- ", gameData.TurnColor, "'s King is in Check");
        }
    }

    private void UpdateShaderData() {
        // Updates Data related to the Shader

        if (gameState == GameState.NoSelection) {
            // Update Piece Array for Shader
            for (int i = 0; i < 64; i++) {
                PieceId pieceId = DataManager.GetPieceId(Bitmath.GetBitmask(i), gameData.Bitboard);

                PiecePositions[i] = (int)pieceId;
            }

            RendererObj.UpdatePiecePosistions(PiecePositions);

        } else if (gameState == GameState.PieceSelected) {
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
