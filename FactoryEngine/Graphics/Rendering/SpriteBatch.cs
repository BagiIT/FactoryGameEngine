using Brutal.Numerics;
using Brutal.OpenGlApi;
using FactoryEngine.Graphics.OpenGL;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactoryEngine.Graphics.Rendering;

public sealed class SpriteBatch : IDisposable
{
    private const int MaxQuads = 10_000;

    private const int MaxVertices = MaxQuads * 4;
    private const int MaxIndices = MaxQuads * 6;

    private readonly SpriteVertex[] _vertices = new SpriteVertex[MaxVertices];

    private readonly Shader _shader;

    private readonly VertexArray _vao;
    private readonly VertexBuffer _vbo;
    private readonly IndexBuffer _ebo;

    private Texture2D? _currentTexture;

    private float4x4 _viewProjection;

    private int _quadCount;
    private int _vertexCount;

    private bool _begun;
    private bool _disposed;
    
    public int DrawCalls { get; private set; }
    public int QuadCount { get; private set; }
    
    public SpriteBatch()
    {
        string shaderDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Shaders");
        _shader = new Shader(
            Path.Combine(shaderDirectory, "Sprite.vert"),
            Path.Combine(shaderDirectory, "Sprite.frag"));

        _vao = new VertexArray();
        _vao.Bind();

        _vbo = new VertexBuffer();
        _vbo.SetData<SpriteVertex>(_vertices);
        SetVertexAttributes(_vao);
        /*
        _vao.SetAttributes(
            location:0,
            componentCount:2,
            stride:32,
            offset:0);
        
        _vao.SetAttributes(
            location:1,
            componentCount:2,
            stride:32,
            offset:8);

        _vao.SetAttributes(
            location: 2,
            componentCount: 4,
            stride: 32,
            offset: 16);

        uint[] indices = GenerateIndices();
*/
        _ebo = new IndexBuffer(GenerateIndices(MaxQuads));
    }

    private static uint[] GenerateIndices()
    {
        var indices = new uint[MaxIndices];

        for (int i = 0; i < MaxQuads; i++)
        {
            int index = i * 6;
            uint vertex = (uint)(i * 4);

            indices[index + 0] = vertex + 0;
            indices[index + 1] = vertex + 1;
            indices[index + 2] = vertex + 2;
            
            indices[index + 3] = vertex + 2;
            indices[index + 4] = vertex + 3;
            indices[index + 5] = vertex + 0;
        }

        return indices;
    }

    public void Begin(float4x4 viewProjection)
    {
        if (_begun)
            throw new InvalidOperationException("SpriteBatch has already begun");

        _viewProjection = viewProjection;
        
        _quadCount = 0;
        _vertexCount = 0;
        
        _currentTexture = null;
        
        DrawCalls = 0;
        QuadCount = 0;
        _begun = true;
    }

    public void Draw(Texture2D texture, float2 position, float2 size, float4 tint)
    {
        Draw(new TextureRegion(texture,float2.Zero,float2.One),position,size,tint);
    }


    public void Draw(TextureRegion region, float2 position, float2 size, float4 tint)
    {
        if (!_begun)
            throw new InvalidOperationException("Call Begin before Draw");

        Texture2D texture = region.Texture;
        
        if (_quadCount >= MaxQuads)
            Flush();

        if (_currentTexture != null && !ReferenceEquals(_currentTexture, texture))
        {
            Flush();
        }
        
        _currentTexture = texture;

        WriteQuad(_vertices.AsSpan(_vertexCount, 4), region, position, size, tint);

        _vertexCount += 4;
        /*
        float x = position.X;
        float y = position.Y;

        float width = size.X;
        float height = size.Y;
        
        var bootomLeftUv = new float2(region.UVMin.X, region.UVMax.Y);
        var bottomRightUv = new float2(region.UVMax.X, region.UVMax.Y);
        var topRightUv = new float2(region.UVMax.X, region.UVMin.Y);
        var topLeftUv = new float2(region.UVMin.X, region.UVMin.Y);

       
*/
        _quadCount++;
        QuadCount++;
    }

    public void Flush()
    {
        if (_quadCount == 0 || _currentTexture == null)
        {
            return;
        }
        
        _shader.Bind();

        _shader.SetMatrix4("uViewProjection"u8, _viewProjection);
        _shader.SetInt("uTexture"u8, 0);
        _currentTexture.Bind(0);
        
        _vao.Bind();
        _vbo.SetData<SpriteVertex>(_vertices.AsSpan(0,_vertexCount));
        
        OpenGl.DrawIndexed(GlTopology.Triangles, GlIndexType.UInt, _quadCount * 6, 1,0,0,0);

        DrawCalls++;

        _quadCount = 0;
        _vertexCount = 0;
        
        _currentTexture = null;
    }

    public void End()
    {
        if (!_begun)
        {
            throw new InvalidOperationException("SpriteBatch has not begun.");
        }
        Flush();
        
        _begun = false;
    }

    internal static void SetVertexAttributes(VertexArray vao)
    {
        vao.SetAttributes(location: 0, componentCount: 2, stride: 32, offset: 0);
        vao.SetAttributes(location:1,componentCount:2,stride:32,offset:8);
        vao.SetAttributes(location:2,componentCount:4,stride:32,offset:16);
    }

    internal static uint[] GenerateIndices(int quadCount)
    {
        var indices = new uint[checked(quadCount * 6)];
        for (int i = 0; i < quadCount; i++)
        {
            int index = i * 6;
            uint vertex = (uint)(i * 4);
            
            indices[index + 0] = vertex + 0;
            indices[index + 1] = vertex + 1;
            indices[index + 2] = vertex + 2;
            indices[index + 3] = vertex + 2;
            indices[index + 4] = vertex + 3;
            indices[index + 5] = vertex + 0;
        }

        return indices;
    }

    public static void WriteQuad(Span<SpriteVertex> vertices, TextureRegion region, float2 position, float2 size,
        float4 tint)
    {
        float left = position.X;
        float bottom = position.Y;
        float right = left + size.X;
        float top = bottom + size.Y;

        vertices[0] = new SpriteVertex(new float2(left, bottom), new float2(region.UVMin.X, region.UVMax.Y), tint);
        vertices[1] =new SpriteVertex(new float2(right, bottom), new float2(region.UVMax.X, region.UVMax.Y), tint);
        vertices[2] =new SpriteVertex(new float2(right, top), new float2(region.UVMax.X, region.UVMin.Y), tint);
        vertices[3] =new SpriteVertex(new float2(left, top), new float2(region.UVMin.X, region.UVMin.Y), tint);
    }

    internal void DrawMesh(SpriteMesh mesh)
    {
        if (!_begun)
            throw new InvalidOperationException($"Call Begin before DrawMesh");
        
        Flush();
        
        _shader.Bind();
        _shader.SetMatrix4("uViewProjection"u8, _viewProjection);
        _shader.SetInt("uTexture"u8, 0);
        mesh.Texture.Bind(0);
        
        mesh.Draw();

        DrawCalls++;
        QuadCount += mesh.QuadCount;
    }
    
    
    
    public void Dispose()
    {
        if(_disposed)
            return;
        
        _vao.Dispose();
        _vbo.Dispose();
        _ebo.Dispose();
        
        _shader.Dispose();

        _disposed = true;
    }
}