using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Backends;
using FactoryEngine.Graphics.Rendering;

namespace FactoryEngine;

public sealed class Application : IDisposable
{
    private readonly Window _window;
    private Renderer2D? _renderer = null;
    private readonly IGame _game;

    private bool _disposed;
    
    public Application(IGame game)
    {
        _window = new Window(1280, 720, "MyGame");
        Input.Initialize(_window);
        _game = game;
    }

    public void Run()
    {
        _game.Initialize();
        _renderer = _game.Renderer;

        var imGuiContext = ImGui.CreateContext();

        try
        {
            using var imGuiGlfw = new GlfwBackend(_window.Handle, GlfwBackend.ClientApi.OpenGL);
            using var imGuiOpenGl = new OpenGlBackend();
            Time.Initialize();
            while (!_window.ShouldClose)
            {
                Input.BeginFrame();
                _window.PollEvents();

                Input.UpdateMouseButtons();
                Input.UpdateKeyboard();
                if (Input.WasKeyPressed(GlfwKey.F8))
                {
                    _window.SetVSync(!_window.VSyncEnabled);

                    Console.WriteLine(_window.VSyncEnabled ? "VSync on" : "VSync off");
                }

                if (_window.ShouldClose)
                    break;

                Time.Update();

                Update();
                Render(imGuiGlfw, imGuiOpenGl);

                _window.SwapBuffers();
            }
        }
        finally
        {
            ImGui.DestroyContext(imGuiContext);
        }
    }

    public void Update()
    {
        _game.Update(Time.DeltaTime, _renderer);
    }

    private void Render(GlfwBackend imGuiGlfw, OpenGlBackend imGuiOpenGl)
    {
        int width = _window.FramebufferWidth;
        int height = _window.FramebufferHeight;
        
        if(width <= 0 || height <= 0)
            return;
        
        _renderer?.BeginFrame(width, height);
        
        imGuiGlfw.NewFrame();
        imGuiOpenGl.NewFrame();
        
        ImGui.NewFrame();
        ImString.SharedStorage.Reset();
        
        _game.Render();
        ImGui.Render();
        imGuiOpenGl.RenderDrawData(ImGui.GetDrawData());
        
        _renderer.EndFrame();
    }

    public void Dispose()
    {
        if(_disposed)
            return;
        
        _game.Dispose();
        _window.Dispose();

        _disposed = true;
    }
}


/*

public sealed class Application : IDisposable
{
    private readonly Window _window;
    private Renderer2D _renderer;
    private readonly FactorySim.Game _game;

    private bool _disposed;
    
    
    public Application()
    {
        _window = new Window(1280, 720, "MyGame");
        
        Input.Initialize(_window);
        
        _game = new FactorySim.Game.Game();
    }
    
    public void Run()
    {
        _game.Initialize();
        _renderer = _game.Renderer;

        var imGuiContext = ImGui.CreateContext();

        try
        {
            using var imGuiGlfw = new GlfwBackend(_window.Handle, GlfwBackend.ClientApi.OpenGL);
            using var imGuiOpenGl = new OpenGlBackend();


            Time.Initialize();

            while (!_window.ShouldClose)
            {
                Input.BeginFrame();
                _window.PollEvents();

                Input.UpdateMouseButtons();
                Input.UpdateKeyboard();

                if (Input.WasKeyPressed(GlfwKey.F8))
                {
                    _window.SetVSync(!_window.VSyncEnabled);
                    Console.WriteLine(_window.VSyncEnabled ? "VSync on" : "VSync off");
                }

                if (_window.ShouldClose)
                    break;

                Time.Update();

                Update();
                Render(imGuiGlfw, imGuiOpenGl);

                _window.SwapBuffers();
            }
        }
        finally
        {
            ImGui.DestroyContext(imGuiContext);
        }
    }

    private void Update()
    {
        _game.Update(Time.DeltaTime, _renderer);
    }

    private void Render(GlfwBackend imGuiGlfw, OpenGlBackend imGuiOpenGl)
    {
        int width = _window.FramebufferWidth;
        int height = _window.FramebufferHeight;
        
        if(width <= 0 || height <= 0)
            return;
        
        _renderer.BeginFrame(width, height);
        
        imGuiGlfw.NewFrame();
        imGuiOpenGl.NewFrame();
        ImGui.NewFrame();
        ImString.SharedStorage.Reset();
        
        _game.Render();
        
        ImGui.Render();
        imGuiOpenGl.RenderDrawData(ImGui.GetDrawData());
        
        _renderer.EndFrame();
    }

    public void Dispose()
    {
        if(_disposed)
            return;
        
        _renderer.Dispose();
        _game.Dispose();
        _window.Dispose();
        
        _disposed = true;
    }
}*/