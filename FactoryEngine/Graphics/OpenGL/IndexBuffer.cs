using Brutal.OpenGlApi;

namespace FactorySim.Engine.Graphics.OpenGL;

//make and bind after VAO vertexArrayss

public sealed class IndexBuffer : IDisposable
{
    private readonly GlBuffer _buffer;
    private bool _disposed;
    
    public int Count { get; }

    public IndexBuffer(uint[] indices)
    {
        Count = indices.Length;

        _buffer = OpenGl.GenBuffer();

        Bind();
        
        OpenGl.BufferData(GlBindTarget.ElementArrayBuffer,
            indices,
            GlBufferUsage.StaticDraw);
    }

    public void Bind()
    {
        _buffer.Bind(GlBindTarget.ElementArrayBuffer);
    }
    
    public void Dispose()
    {
        if(_disposed)
            return;
        
        OpenGl.DeleteBuffers([_buffer]);

        _disposed = true;
    }
}