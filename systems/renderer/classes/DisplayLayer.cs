using System;
using Godot;

namespace Chess.systems.renderer.classes;

public sealed class DisplayLayer {
    public Rid Item { get; private set; }
    public Rid Material { get; private set; }
    public Transform2D LocalTransform { get; private set; }

    // Creation Func
    public DisplayLayer(
        CanvasItem Parent,
        SubViewport subViewport,
        Rect2 SizeRect,
        Transform2D Transform,
        int DrawIndex = 0

    ) {
        Item = RenderingServer.CanvasItemCreate();

        RenderingServer.CanvasItemSetParent(
            Item,
            Parent.GetCanvasItem()
        );

        // Set The Transform of the CanvasItem
        LocalTransform = Transform;

        // RenderingServer.CanvasItemSetTransform(
        //     Item,
        //     Transform
        // );

        // Set Texture Filtering
        RenderingServer.CanvasItemSetDefaultTextureFilter(
            Item,
            RenderingServer.CanvasItemTextureFilter.Nearest
        );

        // Set the z Index of the CanvasItem
        RenderingServer.CanvasItemSetDrawIndex(
            Item,
            DrawIndex
        );

        // Add a Surface Area to the CanvasItem
        RenderingServer.CanvasItemAddTextureRect(
            Item,
            SizeRect,
            subViewport.GetTexture().GetRid()
        );
    }

    // --- Public Funcs ---
    public void SetShaderParameter(String Name, Variant Value) {
        RenderingServer.MaterialSetParam(
            Material,
            Name,
            Value
        );
    }

    public void Free() {
        if (Item.IsValid) {
            RenderingServer.FreeRid(Item);
            Item = new Rid();
        }

        if (Material.IsValid) {
            RenderingServer.FreeRid(Material);
            Material = new Rid();
        }
    }
}
