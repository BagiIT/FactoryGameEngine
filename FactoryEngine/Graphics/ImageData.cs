namespace FactorySim.Engine.Graphics;

public sealed class ImageData
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    
    public ImageData(int width, int height, byte[] pixels)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Invalid image dimensions");

        if (pixels.Length != checked(width * height * 4))
            throw new ArgumentException("Invalid RGBA pixel data.");
        
        Width = width;
        Height = height;
        Pixels = pixels;
    }
}