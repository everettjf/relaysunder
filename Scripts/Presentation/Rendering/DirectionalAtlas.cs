using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace SignalFront;
internal sealed record DirectionalAtlas(Texture2D Body, int Directions, int Columns, int Frame, float LogicalSize)
{
    public static DirectionalAtlas Load(string directory, string label)
    {
        using var document = JsonDocument.Parse(FileAccess.GetFileAsString(directory + "atlas-v1.json"));
        var root = document.RootElement;
        int count = root.GetProperty("directions").GetInt32();
        int columns = root.GetProperty("columns").GetInt32();
        int pixels = root.GetProperty("framePixels").GetInt32();
        float size = root.GetProperty("logicalFrameSize").GetSingle();
        var texture = GD.Load<Texture2D>(directory + "body-atlas-v1.png");
        if (root.GetProperty("version").GetInt32() != 1 || count < 4 || columns <= 0 || pixels <= 0 || !float.IsFinite(size) || size <= 0 || texture == null || texture.GetSize() != new Vector2(columns * pixels, (count + columns - 1) / columns * pixels))
            throw new InvalidOperationException($"Invalid {label} atlas");
        return new(texture, count, columns, pixels, size);
    }

    public Rect2 Region(int frame) => new(new Vector2(frame % Columns, frame / Columns) * Frame, Vector2.One * Frame);
    public bool Hit(Vector2 centeredPoint, int frame, Dictionary<Texture2D, Image> masks)
    {
        var local = centeredPoint + Vector2.One * LogicalSize * .5f;
        if (local.X < 0 || local.Y < 0 || local.X >= LogicalSize || local.Y >= LogicalSize)
            return false;
        if (!masks.TryGetValue(Body, out var mask))
            masks[Body] = mask = Body.GetImage();
        var pixel = local / LogicalSize * Frame + Region(frame).Position;
        return mask.GetPixel((int)pixel.X, (int)pixel.Y).A >= .15f;
    }
}
