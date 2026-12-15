using Brutal.GlfwApi;
using Brutal.Numerics;
using Brutal.OpenGlApi;

namespace FactorySim.Engine.Platform;

public sealed class Window : IDisposable 
{
    private readonly GlfwWindow _window;
    public GlfwWindow Handle => _window;
    private bool _disposed;
    
    public int FramebufferWidth { get; private set; }
    public int FramebufferHeight { get; private set; }

    public int Width => _window.Size.X;
    public int Height => _window.Size.Y;

    public bool ShouldClose => _window.ShouldClose;
    
    public bool VSyncEnabled { get; private set; }

    public void SetVSync(bool enabled)
    {
        Glfw.SwapInterval(enabled ? 1 : 0);
        VSyncEnabled = enabled;
    }

    public Window(int width, int height, string title)
    {
        if (!Glfw.Init())
            throw new InvalidOperationException("Failed to init GLFW.");

        try
        {
            Glfw.WindowHint(GlfwWindowHint.ContextVersionMajor, 3);
            Glfw.WindowHint(GlfwWindowHint.ContextVersionMinor, 3);
            Glfw.WindowHint(GlfwWindowHint.OpenGlProfile, Glfw.Constants.GLFW_OPENGL_CORE_PROFILE);
            Glfw.WindowHint(GlfwWindowHint.Resizable, 1);

            _window = Glfw.CreateWindow(new GlfwWindow.CreateInfo
            {
                Title = title,
                Size = new int2(width, height),
            });
            
            Console.WriteLine($"Window size: {_window.Size}");
            Console.WriteLine($"Framebuffer size: {_window.FramebufferSize}");

            FramebufferWidth = _window.FramebufferSize.X;
            FramebufferHeight = _window.FramebufferSize.Y;

            _window.OnFramebufferSize += (window, size) =>
            {
                FramebufferWidth = size.X;
                FramebufferHeight = size.Y;
            };
            try
            {
                _window.MakeContextCurrent();

                unsafe
                {
                    if (!Glad.Initialize(Glfw.PInvoke.GetProcAddress))
                    {
                        throw new InvalidOperationException("Failed to initialize GLFW.");
                    }
                }

                SetVSync(true);
            }
            catch
            {
                _window.Dispose();
                throw;
            }
        }
        catch
        {
            Glfw.Terminate();
            throw;
        }
    }

    public void PollEvents()
    {
        Glfw.PollEvents();
    }

    public void SwapBuffers()
    {
        _window.SwapBuffers();
    }
    
    public void Dispose()
    {
        if(_disposed)
            return;
        _window.Dispose();
        Glfw.Terminate();
        
        _disposed = true;
    }
}