using Godot;
using System;
using System.Linq;

using Chess.systems.game.consts;
using Chess.systems.renderer.classes;
using System.Reflection.Metadata;
using System.Runtime.Intrinsics.X86;

namespace Chess.systems.renderer;

// enums
enum CellTexs : int {
    HeadUp = 0,
    HeadRight = 1,
    HeadDown = 2,
    HeadLeft = 3,
    BodyUp = 4,
    BodyRight = 5,
    BodyDown = 6,
    BodyLeft = 7
}

[GlobalClass]
public partial class Renderer : Node2D {
    // signals
    // exports
    // --- Consts ---
    const String BoardShaderPath = "res://assets/shaders/board/board.gdshader";
    // const String SnakeShaderPath = "res://assets/shaders/board/piece.gdshader";
    const String SpriteSheetPath = "res://assets/images/pieces/spritesheet.png";
    // --- Public Vars ---
    public int SizeMult = 8;
    // --- Private Vars ---
    private Rid SpriteSheet;
    // * Obj Vars
    private SubViewport subViewport;
    private ShaderLayer BoardLayer;
    private DisplayLayer displayLayer;
    // * Layer Vars
    private Rect2 RenderRect;
    private Transform2D BoardTransform;
    // * Tile Highlighting
    private int HoveredTile = -1;
    private int[] TileStates = new int[64];
    private int[] AssembledtileStates = new int[64];
    // --- Override Methods ---
    public override void _Ready() {
        Setup();
    }
    public override void _ExitTree() {
        base._ExitTree();
        // Free all Layers
        BoardLayer.Free();
        // SnakeLayer.Free();
    }
    public override void _Process(double delta) {
    }
    // --- Public Methods ---
    // * Tile Funcs
    public void SetHoveredTile(int newHoveredTile) {
        // Sets the Hovered Tile
        HoveredTile = newHoveredTile;

        AssembleTileStates();
    }
    public void SetTileStates(int[] newTileStates) {
        // Sets the TileStates
        TileStates = newTileStates;

        AssembleTileStates();
    }
    public void AssembleTileStates() {
        // Assembles Tile States and Sends it to the Shader

        Array.Copy(TileStates, AssembledtileStates, 64);

        if (HoveredTile != -1) {
            AssembledtileStates[HoveredTile] = 1;
        }

        BoardLayer.SetShaderParameter("TileStates", AssembledtileStates);
    }
    // * Piece Funcs
    public void UpdatePiecePosistions(int[] PiecePosistions) {
        BoardLayer.SetShaderParameter("PiecePosistions", PiecePosistions);
    }
    public void UpdatePieceOffsets(float[] PieceOffsets) {
        BoardLayer.SetShaderParameter("PieceOffsets", PieceOffsets);
    }
    // --- Private Methods ---
    private void Setup() {
        // * Setup Subviewport
        subViewport = new SubViewport {
            Size = new Vector2I(288, 288),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };

        this.AddChild(subViewport);

        // * Setup Shader Layer

        Shader GridShader = GD.Load<Shader>(BoardShaderPath);

        BoardLayer = new ShaderLayer(
            subViewport,
            GridShader,
            new Rect2(Vector2.Zero, Consts.BoardPixelSize),
            Transform2D.Identity,
            0
        );

        SpriteSheet = GD.Load<Texture2D>(SpriteSheetPath).GetRid();

        BoardLayer.SetShaderParameter("BoardSize", 8);

        BoardLayer.SetShaderParameter("BrightTileColor", new Godot.Vector4(1, 1, 1, 1));
        BoardLayer.SetShaderParameter("DarkTileColor", new Godot.Vector4(0, 0, 0, 1));

        BoardLayer.SetShaderParameter("SpriteSheet", SpriteSheet);

        // * Make Display Layer

        Vector2 ScreenSize = GetViewportRect().Size;
        Vector2 RenderSize = Consts.BoardPixelSize;

        RenderRect = new Rect2(Vector2.Zero, RenderSize);
        BoardTransform = new(new Vector2(SizeMult, 0), new Vector2(0, SizeMult), ScreenSize / 2 - RenderSize * SizeMult / 2);

        DisplayLayer displayLayer = new DisplayLayer(
            this,
            subViewport,
            RenderRect,
            BoardTransform,
            0
        );

        // Make Snake Layer
        // Shader SnakeShader = GD.Load<Shader>(SnakeShaderPath);

        // SnakeLayer = new ShaderLayer(
        //     this,
        //     SnakeShader,
        //     RenderRect,
        //     1
        // );

        // SpriteSheet = GD.Load<Texture2D>(SpriteSheetPath).GetRid();
        // SnakeLayer.SetShaderParameter("SpriteSheet", SpriteSheet);

        // SnakeLayer.SetShaderParameter("GridSize", Consts.GridDimensions);
        // SnakeLayer.SetShaderParameter("CellAmount", Consts.CellAmount);

        // (ShaderMat as ShaderMaterial).SetShaderParameter("SpritePixelSize", Consts.SpritePixelSize);
    }
}

