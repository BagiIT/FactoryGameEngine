using Brutal.OpenGlApi;
using Brutal.Numerics;

namespace FactorySim.Engine.Graphics.OpenGL;

public sealed class Shader : IDisposable
{
    private GlProgram _program;
    private bool _disposed;

    public Shader(string vertexPath, string fragmentPath)
    {
        string vertexSource = File.ReadAllText(vertexPath);
        string fragmentSource = File.ReadAllText(fragmentPath);

        using var vertexShader = OpenGl.CreateShader(GlShaderType.Vertex).SetSource(vertexSource).Compile();
        using var fragmentShader = OpenGl.CreateShader(GlShaderType.Fragment).SetSource(fragmentSource).Compile();
        _program = OpenGl.CreateProgram().Attach(vertexShader, fragmentShader).Link();
    }

    public void Bind()
    {
        _program.Use();
    }

    public void SetInt(ReadOnlySpan<byte> name, int value)
    {
        _program.Uniform(name, value);
    }

    public void SetMatrix4(ReadOnlySpan<byte> name, float4x4 matrix)
    {
        _program.Uniform(name, matrix);
    }

    public void SetFloat2(ReadOnlySpan<byte> name, float2 value)
    {
        _program.Uniform(name, value);
    }

    public void SetFloat4(ReadOnlySpan<byte> name, float4 value)
    {
        _program.Uniform(name, value);
    }
    
    
    public void Dispose()
    {
        if(_disposed) return;
        
        _program.Dispose();
        _disposed = true;
    }
}