using Brutal.OpenGlApi;

namespace FactoryEngine.Graphics.OpenGL;

public sealed class Texture2D : IDisposable
{
    private readonly GlTexture _texture;
    public uint Handle => _texture.Id;
    private bool _disposed;
    
    public int Width { get; }
    public int Height { get; }
    
    public Texture2D(string path) : this(ImageLoader.Load(path)) { }
    
    public Texture2D(ImageData image) : this(image.Width, image.Height, image.Pixels) { }

    /*public unsafe Texture2D(string path)
    {
        using var image = Stb.Load(path, 4);

        if (image.IsNull())
        {
            Stb.TryGetFailureReason(out var reason);

            throw new IOException($"Failed to load texture '{path}' : {reason}");
        }
        
        Width = image.Width;
        Height = image.Height;

        Span<GlTexture> textures = stackalloc GlTexture[1];
        
        OpenGl.GenTextures(textures);
        
        _texture = textures[0];

        Bind();

        var pixels = image.AsSpan().Slice(0, Width * Height *4);

        fixed (byte* pointer = pixels)
        {
            OpenGl.TexImage2D(OpenGl.GL_TEXTURE_2D, 0, (int)OpenGl.GL_RGBA8, Width, Height, 0, OpenGl.GL_RGBA,
                OpenGl.GL_UNSIGNED_BYTE, pointer);
        }
        
        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_MIN_FILTER,
            (int)OpenGl.GL_NEAREST);
        
        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_MAG_FILTER,
            (int)OpenGl.GL_NEAREST);
        
        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_WRAP_S,
            (int)OpenGl.GL_CLAMP_TO_EDGE);
        
        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_WRAP_T,
            (int)OpenGl.GL_CLAMP_TO_EDGE);
    }*/

    public unsafe Texture2D(int width, int height, ReadOnlySpan<byte> pixels)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentNullException(nameof(width));

        if (pixels.Length != checked(width * height * 4))
            throw new ArgumentException("Invalid RGBA pixel data");
        
        Width = width;
        Height = height;
        
        Span<GlTexture> textures = stackalloc GlTexture[1];
        OpenGl.GenTextures(textures);
        
        _texture = textures[0];
        Bind();

        fixed (byte* pointer = pixels)
        {
            OpenGl.TexImage2D(OpenGl.GL_TEXTURE_2D, 0, (int)OpenGl.GL_RGBA8, Width, Height, 0, OpenGl.GL_RGBA,
                OpenGl.GL_UNSIGNED_BYTE, pointer);
        }
        
        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_MIN_FILTER,
            (int)OpenGl.GL_NEAREST);

        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_MAG_FILTER,
            (int)OpenGl.GL_NEAREST);

        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_WRAP_S,
            (int)OpenGl.GL_CLAMP_TO_EDGE);

        OpenGl.TexParameterFloat(
            OpenGl.GL_TEXTURE_2D,
            OpenGl.GL_TEXTURE_WRAP_T,
            (int)OpenGl.GL_CLAMP_TO_EDGE);
    }

    public void Bind(int slot = 0)
    {
        OpenGl.ActiveTexture(OpenGl.GL_TEXTURE0 + (uint)slot);
        OpenGl.BindTexture(OpenGl.GL_TEXTURE_2D, _texture.Id);
    }
    
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        OpenGl.DeleteTextures([_texture]);
        _disposed = true;
    }
}