using Brutal.Numerics;
using Brutal.OpenGlApi;
using FactoryEngine.Graphics.OpenGL;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactoryEngine.Graphics.Rendering;

public sealed class Renderer2D : IDisposable
{
    private readonly SpriteBatch _spriteBatch;

    private readonly Texture2D _whiteTexture;
    
    private bool _disposed;
    
    public int ViewportWidth { get; private set; }
    public int ViewportHeight { get; private set; }

    public int DrawCalls => _spriteBatch.DrawCalls;
    public int QuadCount => _spriteBatch.QuadCount;

    public float4 ClearColor { get; set; } = new float4(0.08f, 0.08f, 0.08f, 1f);

    public Renderer2D()
    {
        _spriteBatch = new SpriteBatch();

        _whiteTexture = new Texture2D(1, 1, new byte[] { 255, 255, 255, 255 });
    }
    

    public void BeginFrame(int width, int height)
    {
        ViewportWidth = width;
        ViewportHeight = height;
        
        OpenGl.Viewport(0,0,width, height);
        
        OpenGl.Enable(GlCapability.Blend);
        OpenGl.BlendFunc(OpenGl.GL_SRC_ALPHA, OpenGl.GL_ONE_MINUS_SRC_ALPHA);
        
        OpenGl.ClearColor(ClearColor);
        OpenGl.Clear(GlClearBit.Color);
    }

    public void EndFrame()
    {
    }

    public void Begin(float4x4 viewProjection)
    {
        _spriteBatch.Begin(viewProjection);
    }

    public void DrawRectangle(float2 postion, float2 size, float4 tint)
    {
       _spriteBatch.Draw(_whiteTexture, postion, size, tint);
    }

    public void DrawSprite(Texture2D texture, float2 position, float2 size)
    {
        DrawSprite(texture, position, size, new float4(1f,1f,1f,1f));
    }

    public void DrawSprite(Texture2D texture, float2 position, float2 size, float4 tint)
    {
        _spriteBatch.Draw(texture,position,size,tint);
    }

    public void DrawSprite(TextureRegion region, float2 position, float2 size)
    {
        DrawSprite(region,position, size, new float4(1f,1f,1f,1f));
    }

    public void DrawSprite(TextureRegion region, float2 postion, float2 size, float4 tint)
    {
        _spriteBatch.Draw(region, postion, size, tint);
    }

    public void DrawMesh(SpriteMesh mesh)
    {
        _spriteBatch.DrawMesh(mesh);
    }

    public void End()
    {
        _spriteBatch.End();
    }
    
    public void Dispose()
    {
        if(_disposed)
            return;
        
        _spriteBatch.Dispose();
        _whiteTexture.Dispose();

        _disposed = true;
    }
}