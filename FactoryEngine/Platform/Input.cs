using Brutal.GlfwApi;
using Brutal.Numerics;

namespace FactorySim.Engine.Platform;

public static class Input
{
    private static GlfwWindow _window = null!;

    private static readonly GlfwKey[] KeyboardKeys = Enum.GetValues<GlfwKey>();

    private static HashSet<GlfwKey> _prevKeyDown = new();
    private static HashSet<GlfwKey> _currKeyDown = new();
    
    public static float ScrollDelta { get; private set; }

    private static bool _leftMouseDown;
    private static bool _leftMousePressed;

    private const int MouseButtonCount = 8;
    
    private static readonly bool [] PreviousButtons = new bool[MouseButtonCount];
    private static readonly bool [] CurrentMouseButtons = new bool[MouseButtonCount];

    public static float2 MousePosition
    {
        get
        {
            var position = _window.CursorPos;
            return new float2((float)position.X, (float)position.Y);
        }
    }
    
    public static void Initialize(Window window)
    {
        _window = window.Handle;
        
        _prevKeyDown.Clear();
        _currKeyDown.Clear();

        _window.OnScroll += (glfwWindow, offset) =>
        {
            ScrollDelta += (float)offset.Y;
        };
    }

    public static void BeginFrame()
    {
        ScrollDelta = 0f;
    }

    public static void UpdateMouseButtons()
    {
        for (int i = 0; i < MouseButtonCount; i++)
        {
            PreviousButtons[i] = CurrentMouseButtons[i];
            CurrentMouseButtons[i] = _window.GetMouseButton((GlfwMouseButton)i) == GlfwButtonAction.Press;
        }
    }

    public static void UpdateKeyboard()
    {
        (_prevKeyDown, _currKeyDown) = (_currKeyDown, _prevKeyDown);
        
        _currKeyDown.Clear();

        foreach (GlfwKey key in KeyboardKeys)
        {
            if((int)key <0)
                continue;
            
            if(_window.GetKey(key) == GlfwKeyAction.Press)
                _currKeyDown.Add(key);
        }
    }

    public static bool IsMouseButtonHeld(GlfwMouseButton button)
    {
        return CurrentMouseButtons[(int)button];
    }

    public static bool WasMouseButtonPressed(GlfwMouseButton button)
    {
        int index = (int)button;
        return CurrentMouseButtons[index] && !PreviousButtons[index];
    }

    public static bool WasMouseButtonReleased(GlfwMouseButton button)
    {
        int index = (int)button;
        return !CurrentMouseButtons[index] && PreviousButtons[index];
    }
    
    

    public static bool IsKeyDown(GlfwKey key)
    {
        return _currKeyDown.Contains(key);
    }

    public static bool IsKeyUp(GlfwKey key)
    {
        return !_currKeyDown.Contains(key);
    }

    public static bool WasKeyPressed(GlfwKey key)
    {
        return _currKeyDown.Contains(key) && !_prevKeyDown.Contains(key);
    }

    public static bool WasKeyReleased(GlfwKey key)
    {
        return !_currKeyDown.Contains(key) && _prevKeyDown.Contains(key);
    }

    public static float2 GetFramebufferMousePosition(int frambufferWidth, int framebufferHeight)
    {
        var mouse = MousePosition;
        var size = _window.Size;

        if (size.X <= 0 || size.Y <= 0)
            return new float2(0f, 0f);

        return new float2(
            mouse.X * frambufferWidth / size.X,
            mouse.Y * framebufferHeight / size.Y);
    }
}