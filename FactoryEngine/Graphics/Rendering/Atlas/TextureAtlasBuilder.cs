using FactorySim.Engine.Graphics.OpenGL;

namespace FactorySim.Engine.Graphics.Rendering;

public sealed class TextureAtlasBuilder<TId> where TId : notnull
{
    private const int Padding = 2;
    private const int InitialSize = 64;
    private const int MaxSize = 4096;

    private readonly Dictionary<TId, ImageData> _images = new();

    public void Add(TId id, string path)
    {
        _images.Add(id, ImageLoader.Load(path));
    }

    public TextureAtlas<TId> Build()
    {
        if (_images.Count == 0)
            throw new InvalidOperationException("The atlas has no images.");

        var sortedImages = _images
            .OrderByDescending(pair => pair.Value.Height)
            .ThenByDescending(pair => pair.Value.Width)
            .ToArray();

        var entries = new Dictionary<TId, AtlasEntry>(_images.Count);

        for (int size = InitialSize; size <= MaxSize; size *= 2)
        {
            entries.Clear();

            if (!TryPack(sortedImages, size, entries))
            {
                continue;
            }

            var pixels = new byte[size * size * 4];
            foreach (var (id,image) in sortedImages)
            {
                CopyWithPadding(image, entries[id], pixels, size);
            }

            var texture = new Texture2D(size, size, pixels);
            return new TextureAtlas<TId>(texture, entries);
        }

        throw new InvalidOperationException($"The images do not fit in a {MaxSize}*{MaxSize} atlas");
    }

    private static bool TryPack(KeyValuePair<TId, ImageData>[] images, int size, Dictionary<TId, AtlasEntry> entries)
    {
        int x = 0;
        int y = 0;
        int rowHeight = 0;

        foreach (var (id,image) in images)
        {
            if (image.Width > size - 2 * Padding || image.Height > size - 2 * Padding)
                return false;

            int paddedWidth = image.Width + 2 * Padding;
            int paddedHeight = image.Height + 2 * Padding;

            if (x + paddedWidth > size)
            {
                x = 0;
                y += rowHeight;
                rowHeight = 0;
            }

            if (y + paddedHeight > size)
                return false;
            
            entries.Add(id, new AtlasEntry(x + Padding, y + Padding, image.Width, image.Height));

            x += paddedWidth;
            rowHeight = Math.Max(rowHeight, paddedHeight);
        }

        return true;
    }

    private static void CopyWithPadding(ImageData image, AtlasEntry entry, byte[] destination, int atlasWidth)
    {
        ReadOnlySpan<byte> source = image.Pixels;

        for (int y = -Padding; y < image.Height + Padding; y++)
        {
            int sourceY = Math.Clamp(y, 0, image.Height - 1);
            for (int x = -Padding; x < image.Width + Padding; x++)
            {
                int sourceX = Math.Clamp(x, 0, image.Width - 1);
                int sourceOffset = (sourceY * image.Width + sourceX) * 4;

                int destinationX = entry.X + x;
                int destinationY = entry.Y + y;
                int destinationOffset = (destinationY * atlasWidth + destinationX) * 4;
                source.Slice(sourceOffset, 4).CopyTo(destination.AsSpan(destinationOffset, 4));
            }
        }
    }
}