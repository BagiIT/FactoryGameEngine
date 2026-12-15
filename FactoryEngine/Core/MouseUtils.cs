using Brutal.Numerics;
using FactoryEngine.Components;
using FactoryEngine.Graphics;
using FactoryEngine.Graphics.Rendering;

namespace FactoryEngine;

public static class MouseUtils
{
    public static int2 GetMouseCoordinates(Camera2D camera, Renderer2D renderer)
    {
        float2 mouseWorld = camera.ScreenToWorld(Input.MousePosition, renderer.ViewportWidth, renderer.ViewportHeight);
        int x = (int)MathF.Floor(mouseWorld.X);
        int y = (int)MathF.Floor(mouseWorld.Y);

        return new int2(x, y);
    }
    public static int2 GetMouseCoordinates(Camera2D camera, CameraViewport viewport)
    {
        float2 mouseWorld = camera.ScreenToWorld(Input.MousePosition, viewport.Width, viewport.Height);
        int x = (int)MathF.Floor(mouseWorld.X);
        int y = (int)MathF.Floor(mouseWorld.Y);

        return new int2(x, y);
    }

    public static bool IsInRange(int2 position, int min, int max)
    {
        if (position.X < min || position.X > max || position.Y < min || position.Y > max)
            return false;
        return true;
    }
    
    public static void PrintMouseInfo(Camera2D camera, Renderer2D renderer)
    {
        float2 mousePosition = Input.GetFramebufferMousePosition(renderer.ViewportWidth, renderer.ViewportHeight);
        float2 mouseWorld = camera.ScreenToWorld(mousePosition, renderer.ViewportWidth, renderer.ViewportHeight);
        
        var mouseTile = new int2((int)MathF.Floor(mouseWorld.X), (int)MathF.Floor(mouseWorld.Y));
        if (Time.FrameCount % 20 == 0)
        {
            Console.WriteLine($"MousePosition from frambuffer : {mousePosition} | " + $"ScreenToWorld: {mouseWorld} |"+ $"Mouse on Tile : {mouseTile}");
        }
    }

    public static int2 GetMouseCoordinates(Camera2D camera, int framebufferWidth, int framebufferHeight)
    {
        if (framebufferWidth <= 0 || framebufferHeight <= 0)
            return new int2(-1, -1);

        var bounds = camera.GetVisibleBounds(framebufferWidth, framebufferHeight);
        float2 mouse = Input.GetFramebufferMousePosition(framebufferWidth,framebufferHeight);
        float x = bounds.Min.X + mouse.X / framebufferWidth * (bounds.Max.X - bounds.Min.X);
        
        float y = bounds.Max.Y - mouse.Y / framebufferHeight * (bounds.Max.Y - bounds.Min.Y);
        return new int2((int)MathF.Floor(x), (int)MathF.Floor(y));
    }
}