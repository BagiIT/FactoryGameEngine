using Brutal.OpenGlApi;

namespace FactorySim.Engine.Graphics.OpenGL;

public sealed class VertexBuffer : IDisposable
{
    private readonly GlBuffer _buffer;
    private bool _disposed;

    public VertexBuffer(float[] vertices)
    {
        _buffer = OpenGl.GenBuffer();

        Bind();
        
        OpenGl.BufferData(
            GlBindTarget.ArrayBuffer,
            vertices,
            GlBufferUsage.StaticDraw);
    }

    public VertexBuffer()
    {
        _buffer = OpenGl.GenBuffer();
    }

    public void Bind()
    {
        _buffer.Bind(GlBindTarget.ArrayBuffer);
    }

    public void SetData<T>(ReadOnlySpan<T> vertices) where T : unmanaged
    {
        Bind();
        OpenGl.BufferData(
            GlBindTarget.ArrayBuffer,
            vertices,
            GlBufferUsage.DynamicDraw);
    }

    public void SetStaticData<T>(ReadOnlySpan<T> vertices) where T : unmanaged
    {
        Bind();
        OpenGl.BufferData(
            GlBindTarget.ArrayBuffer,
            vertices,
            GlBufferUsage.StaticDraw);
    }
    
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }   
        
        OpenGl.DeleteBuffers([_buffer]);
        _disposed = true;
    }
}