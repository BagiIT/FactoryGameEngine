using Brutal.OpenGlApi;

namespace FactorySim.Engine.Graphics.OpenGL;

public sealed class VertexArray : IDisposable
{
    private GlVertexArray _array;
    private bool _disposed;

    public VertexArray()
    {
        _array = OpenGl.GenVertexArray();
    }

    public void Bind()
    {
        _array.Bind();
    }

    public void SetAttributes(uint location, int componentCount, int stride, int offset)
    {
        Bind();
        OpenGl.VertexAttribute(new GlAttribute(location, componentCount, OpenGl.GL_FLOAT, GlScaling.Float, stride, offset));
        OpenGl.EnableVertexAttribArray(location);
    }
    
    public void Dispose()
    {
        if(_disposed)
            return;
        
        OpenGl.DeleteVertexArrays([_array]);
        _disposed = true;
    }
}