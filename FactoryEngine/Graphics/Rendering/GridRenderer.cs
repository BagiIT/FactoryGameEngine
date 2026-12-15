using Brutal.Numerics;
using Brutal.OpenGlApi;
using FactorySim.Engine.Graphics.OpenGL;

namespace FactorySim.Engine.Graphics.Rendering;

public sealed class GridRenderer : IDisposable
{
    private readonly Shader _shader;

    private readonly VertexArray _gridVao;
    private readonly VertexBuffer _gridVbo;
    private readonly int _gridVertexCount;

    private readonly VertexArray? _boundaryVao;
    private readonly VertexBuffer? _boundaryVbo;
    private readonly int _boundaryVertexCount;
    
    public float2 Origin { get; set; }

    public float4 Color { get; set; } = new float4(0.35f, 0.35f, 0.35f, 1f);
    public bool Visible { get; set; } = true;

    public GridRenderer(int columns, int rows, int chunkSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);

        string shaderDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Shaders");

        _shader = new Shader(
            Path.Combine(shaderDirectory, "Color.vert"),
            Path.Combine(shaderDirectory, "Color.frag"));

        float[] gridVertices = GenerateGridVertices(columns, rows);
        _gridVertexCount = gridVertices.Length / 2;

        _gridVao = new VertexArray();
        _gridVao.Bind();
        _gridVbo = new VertexBuffer(gridVertices);
        _gridVao.SetAttributes(location: 0, componentCount: 2, stride: 2 * sizeof(float), offset: 0);

        float[] boundaryVertices = GenerateBoundaryVertices(columns, rows, chunkSize);
        _boundaryVertexCount = boundaryVertices.Length / 2;

        if (_boundaryVertexCount > 0)
        {
            _boundaryVao = new VertexArray();
            _boundaryVao.Bind();
            _boundaryVbo = new VertexBuffer(boundaryVertices);
            _boundaryVao.SetAttributes(location: 0, componentCount: 2, stride: 2 * sizeof(float), offset: 0);
        }
    }

    private static float[] GenerateGridVertices(int columns, int rows)
    {
        var vertices = new List<float>();

        for (int x = 0; x <= columns; x++)
        {
            vertices.AddRange([x, 0, x, rows]);
        }

        for (int y = 0; y <= rows; y++)
        {
            vertices.AddRange([0, y, columns, y]);
        }

        return vertices.ToArray();
    }

    private static float[] GenerateBoundaryVertices(int columns, int rows, int chunkSize)
    {
        const float thickness = 0.2f;
        const float halfThickness = thickness / 2f;

        var vertices = new List<float>();

        for (int x = chunkSize; x < columns; x += chunkSize)
        {
            AddRectangle(vertices, x - halfThickness, 0f, x + halfThickness, rows);
        }

        for (int y = chunkSize; y < rows; y += chunkSize)
        {
            AddRectangle(vertices, 0f, y - halfThickness, columns, y + halfThickness);
        }

        return vertices.ToArray();
    }

    private static void AddRectangle(
        List<float> vertices, float left, float bottom, float right, float top)
    {
        vertices.AddRange([
            left, bottom,
            right, bottom,
            right, top,
            right, top,
            left, top,
            left, bottom
        ]);
    }

    public void Render(float4x4 viewProjection)
    {
        if (!Visible)
            return;

        _shader.Bind();
        _shader.SetMatrix4("uViewProjection"u8, viewProjection);
        _shader.SetFloat2("uPosition"u8, Origin);
        _shader.SetFloat2("uSize"u8, float2.One);
        _shader.SetFloat4("uColor"u8, Color);

        _gridVao.Bind();
        OpenGl.Draw(GlTopology.Lines, _gridVertexCount, 1, 0, 0);

        if (_boundaryVao is not null)
        {
            _boundaryVao.Bind();
            OpenGl.Draw(GlTopology.Triangles, _boundaryVertexCount, 1, 0, 0);
        }
    }

    public void Dispose()
    {
        _boundaryVao?.Dispose();
        _boundaryVbo?.Dispose();
        _gridVao.Dispose();
        _gridVbo.Dispose();
        _shader.Dispose();
    }
}