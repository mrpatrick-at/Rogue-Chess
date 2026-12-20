using Godot;
using System.Collections.Generic;

using Chess.systems.game.consts;
using Chess.systems.game.board;
using Chess.systems.player.enums;
using Chess.systems.game.data;

namespace Chess.systems.player;
// enums
public partial class Player : Node2D {
    // consts
    // exports
    // signals
    [Signal] public delegate void MouseStateChangedEventHandler(int MouseTileInt, Clicktype Clicktype);
    [Signal] public delegate void ToggleEscMenuEventHandler();
    // --- Public Vars ---
    // public Board board;
    // public CenterContainer BoardContainer;
    public bool IsMenuOpen = false;
    // public int IndexBelowMouse = 0;
    public List<int> HighlightedTiles = [];
    public bool IsPieceSelected = false;
    public int SelectedPieceIndex = 0;
    public ulong SelectedPieceMoves;
    // --- Private Vars ---
    private Vector2 MousePos = Vector2.Zero;
    private int MouseTileInt = -1;
    // --- Override Methods ---
    public override void _Ready() {
        // BoardContainer = GetNode<CenterContainer>("BoardContainer");
        // board = new Board();
        // BoardContainer.AddChild(board);
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta) {
        MousePos = GetGlobalMousePosition();

        int newMouseTileInt = ConvertVec2ToTileInt(MousePos);

        if (MouseTileInt != newMouseTileInt) {
            // Hovered Tile is diffrent then last hovered Tile
            EmitSignal(SignalName.MouseStateChanged, newMouseTileInt, (int)Clicktype.None);
        }

        MouseTileInt = newMouseTileInt;
    }

    public override void _Input(InputEvent @event) {
        base._Input(@event);
        if (@event is InputEventMouseButton MouseInput) {
            HandleMouseInput(MouseInput);
        }
        if (@event is InputEventKey KeyInput) {
            HandleKeyInput(KeyInput);
        }
    }
    // public void _OnMenuStateChanged(bool TmpIsMenuOpen) {
    //     IsMenuOpen = TmpIsMenuOpen;
    //     GD.Print("Menu State Changed");
    // }
    // public methods

    // private methods
    private static int ConvertVec2ToTileInt(Vector2 MousePos) {
        // Takes a vec2, and if inside board returns the TileInt, else returns -1

        if (MousePos.X >= 0 && MousePos.X < Consts.BoardPixelSize.X && MousePos.Y >= 0 && MousePos.Y < Consts.BoardPixelSize.Y) {
            // Is inside board

            Vector2I boardPos = (Vector2I)MousePos / Consts.CellPixelSize;

            return boardPos.X + boardPos.Y * Consts.BoardSize.X;
        }

        // Outside Board

        return -1;
    }
    private void HandleMouseInput(InputEventMouseButton MouseInput) {
        if (!MouseInput.Pressed) {
            return;
        }

        int Click = MouseInput.ButtonIndex switch {
            MouseButton.Left => (int)Clicktype.Left,
            MouseButton.Right => (int)Clicktype.Right,
            MouseButton.Middle => (int)Clicktype.Middle,
            _ => (int)Clicktype.None
        };

        EmitSignal(SignalName.MouseStateChanged, MouseTileInt, Click);
    }
    private void HandleKeyInput(InputEventKey KeyInput) {
        if (KeyInput.IsActionReleased("_input_esc")) {
            EmitSignal(SignalName.ToggleEscMenu);
        }
    }
}


