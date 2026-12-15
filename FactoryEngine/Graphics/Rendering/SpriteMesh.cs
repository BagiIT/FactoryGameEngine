using Brutal.OpenGlApi;
using FactorySim.Engine.Graphics.OpenGL;

namespace FactorySim.Engine.Graphics.Rendering;

public sealed class SpriteMesh : IDisposable
{
    private readonly VertexArray _vao;
    private readonly VertexBuffer _vbo;
    private readonly IndexBuffer _ebo;
    
    public Texture2D Texture { get; }
    public int QuadCount { get; }

    public SpriteMesh(Texture2D texture, ReadOnlySpan<SpriteVertex> verticies)
    {
        if (verticies.IsEmpty || verticies.Length % 4 != 0)
            throw new ArgumentException("Expected four verticies per quad");
        
        Texture = texture;
        QuadCount = verticies.Length / 4;

        uint[] indices = SpriteBatch.GenerateIndices(QuadCount);

        _vao = new VertexArray();
        _vao.Bind();


        _vbo = new VertexBuffer();
        _vbo.SetStaticData<SpriteVertex>(verticies);
        SpriteBatch.SetVertexAttributes(_vao);

        _ebo = new IndexBuffer(indices);
    }

    public void Draw()
    {
        _vao.Bind();
        _ebo.Bind();
        
        OpenGl.DrawIndexed(
            GlTopology.Triangles,
            GlIndexType.UInt,
            QuadCount * 6,
            1,0,0,0);
    }
    
    public void Dispose()
    {
        _vao.Dispose();
        _vbo.Dispose();
        _ebo.Dispose();
    }
}