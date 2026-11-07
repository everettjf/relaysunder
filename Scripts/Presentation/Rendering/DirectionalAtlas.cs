// DirectionalAtlas.cs — 加载并校验方向图集，提供帧区域与 alpha 命中查询；ArtImages 为点击与缩略图提供可逐像素读取的 CPU 副本。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Load、Hit、ArtImages.AlphaMask。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace SignalFront;
/// <summary>加载并校验方向图集，提供帧区域与 alpha 命中查询。</summary>
internal sealed record DirectionalAtlas(Texture2D Body, int Directions, int Columns, int Frame, float LogicalSize)
{
    public Vector2[]? MuzzleOffsets { get; init; }
    /// <summary>加载元数据与纹理并校验方向帧布局；资源契约不一致时应在加载处暴露。</summary>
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
        Vector2[]? muzzles=null;
        if(root.TryGetProperty("muzzleOffsets",out var offsets))
        {
            if(offsets.GetArrayLength()!=count)throw new InvalidOperationException($"Invalid {label} muzzle count");
            muzzles=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                if(offsets[i].GetArrayLength()!=2)throw new InvalidOperationException($"Invalid {label} muzzle point");
                muzzles[i]=new(offsets[i][0].GetSingle(),offsets[i][1].GetSingle());
                if(!muzzles[i].IsFinite())throw new InvalidOperationException($"Non-finite {label} muzzle");
            }
        }
        return new(texture, count, columns, pixels, size){MuzzleOffsets=muzzles};
    }

    public Rect2 Region(int frame) => new(new Vector2(frame % Columns, frame / Columns) * Frame, Vector2.One * Frame);
    /// <summary>将局部命中位置换算到对应方向帧，并以 alpha 检查可见轮廓。</summary>
    public bool Hit(Vector2 centeredPoint, int frame, Dictionary<Texture2D, Image> masks)
    {
        var local = centeredPoint + Vector2.One * LogicalSize * .5f;
        if (local.X < 0 || local.Y < 0 || local.X >= LogicalSize || local.Y >= LogicalSize)
            return false;
        if (!masks.TryGetValue(Body, out var mask))
            masks[Body] = mask = ArtImages.AlphaMask(Body);
        var pixel = local / LogicalSize * Frame + Region(frame).Position;
        return mask.GetPixel((int)pixel.X, (int)pixel.Y).A >= .15f;
    }
}

/// <summary>CPU copies of art textures. Unit atlases are VRAM-compressed: the exported arm64 build carries them as
/// ASTC, which the runtime cannot decompress on the CPU, so picking reads the one-bit mask tools/build_pick_masks.py
/// ships beside each compressed atlas (`<atlas>.png.pick`; a bit is set where alpha >= 0.15, the threshold every
/// caller applies). Lossless art is read directly. Copies are made once on the game thread and cached by callers.</summary>
internal static class ArtImages
{
    private static ReadOnlySpan<byte> PickMagic => "RA7PICK1"u8;
    /// <summary>An uncompressed RGBA copy without mipmaps; null when the texture has no image. Only for lossless art:
    /// a VRAM-compressed texture that cannot be decompressed here comes back compressed.</summary>
    public static Image? Readable(Texture2D texture)
    {
        var image = texture.GetImage();
        if (image == null || image.IsEmpty()) return image;
        if (image.IsCompressed()) image.Decompress();
        if (image.IsCompressed()) return image;
        if (image.HasMipmaps()) image.ClearMipmaps();
        if (image.GetFormat() != Image.Format.Rgba8) image.Convert(Image.Format.Rgba8);
        return image;
    }
    /// <summary>A picking mask the size of the texture: GetPixel(..).A is at least 0.15 exactly where the art is.</summary>
    public static Image AlphaMask(Texture2D texture)
    {
        if (PickMask(texture) is { } shipped) return shipped;
        var image = Readable(texture) ?? Image.CreateEmpty(1, 1, false, Image.Format.La8);
        if (image.IsCompressed()) throw new InvalidOperationException($"No picking mask for compressed art: {texture.ResourcePath}");
        if (!image.IsEmpty()) image.Convert(Image.Format.La8);
        return image;
    }
    /// <summary>The shipped one-bit mask expanded to LA8, or null when the texture has none (lossless art).</summary>
    private static Image? PickMask(Texture2D texture)
    {
        string path = texture.ResourcePath;
        if (string.IsNullOrEmpty(path) || !FileAccess.FileExists(path + ".pick")) return null;
        byte[] bytes = FileAccess.GetFileAsBytes(path + ".pick");
        const int header = 8 + 9 + 32;
        if (bytes.Length < header || !bytes.AsSpan(0, 8).SequenceEqual(PickMagic))
            throw new InvalidOperationException($"Invalid picking mask: {path}");
        int width = BitConverter.ToInt32(bytes, 8), height = BitConverter.ToInt32(bytes, 12);
        if (new Vector2(width, height) != texture.GetSize())
            throw new InvalidOperationException($"Picking mask does not match its atlas: {path}");
        int stride = (width + 7) / 8;
        var bits = new byte[stride * height];
        using (var input = new System.IO.MemoryStream(bytes, header, bytes.Length - header))
        using (var inflate = new System.IO.Compression.ZLibStream(input, System.IO.Compression.CompressionMode.Decompress))
            inflate.ReadExactly(bits);
        var data = new byte[width * height * 2];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int at = (y * width + x) * 2;
            data[at] = 255;
            data[at + 1] = (byte)(((bits[y * stride + (x >> 3)] >> (7 - (x & 7))) & 1) * 255);
        }
        return Image.CreateFromData(width, height, false, Image.Format.La8, data);
    }
}
