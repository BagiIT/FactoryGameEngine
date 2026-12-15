using Brutal.StbApi;
using FactoryEngine.Graphics;

namespace FactoryEngine;

public static class ImageLoader
{
    public static unsafe ImageData Load(string path)
    {
        using var image = Stb.Load(path, 4);

        if (image.IsNull())
        {
            Stb.TryGetFailureReason(out var reason);
            throw new IOException($"Failed to load texture '{path}' : {reason}");
        }
        
        int width = image.Width;
        int height = image.Height;
        int byteCount = checked(width * height * 4);

        byte[] pixels = image.AsSpan().Slice(0, byteCount).ToArray();

        return new ImageData(width, height, pixels);
    }
}