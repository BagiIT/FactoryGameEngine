using Brutal.Numerics;
using Brutal.VulkanApi;

namespace FactorySim.Engine.Graphics;

public sealed class Camera2D
{
    public float2 Velocity { get; private set; }

    public float MoveSpeed { get; set; } = 10f;

    public float Acceleration { get; set; } = 15f;

    public float Deceleration { get; set; } = 20f;
    
    public float2 Position { get; set; } = float2.Zero;

    
    private float _zoom = 1f;
    
    public float MinZoom { get; set; } = -0.125f;
    public float MaxZoom { get; set; } = 4f;
    public float Zoom { get; private set; } = 1f;
    public float TargetZoom { get; private set; } = 1f;
    public float ZoomSmoothing { get; set; } = 15f;
    
    
    public float PixelsPerUnit { get; set; } = 32f;

    public void Move(float2 direction, float deltaTime)
    {
        float speed = MoveSpeed / Zoom;
        float2 targetVelocity = direction * speed;
        bool isMoving = direction.X != 0 || direction.Y != 0f;
        
        float smoothing = isMoving ? Acceleration : Deceleration;

        float t = 1f - MathF.Exp(-smoothing * deltaTime);
        Velocity += (targetVelocity - Velocity) * t;

        if (!isMoving && MathF.Abs(Velocity.X) < 0.001f && MathF.Abs(Velocity.Y) < 0.001f)
        {
            Velocity = float2.Zero;
        }

        Position += Velocity * deltaTime;
    }
    public void ZoomBy(float factor)
    {
        TargetZoom = Math.Clamp(TargetZoom * factor, MinZoom, MaxZoom);
    }

    public void Update(float deltaTime)
    {
        float t = 1f - MathF.Exp(-ZoomSmoothing * deltaTime);
        Zoom += (TargetZoom - Zoom) * t;

        if (MathF.Abs(TargetZoom - Zoom) < 0.0001f)
        {
            Zoom = TargetZoom;
        }
    }

    
    
    
    
    
    public float4x4 GetViewProjection(int viewportWidth, int viewportHeight)
    {
        float scale = PixelsPerUnit * Zoom;

        float width = viewportWidth / scale;
        float height = viewportHeight / scale;

        var view = float4x4.CreateTranslation(-Position.X, -Position.Y, 0f);

        var projection = float4x4.CreateOrthographic(width, height, -1f, 1f);

        return view * projection;
    }

    public Bounds2D GetVisibleBounds(int viewportWidth, int viewportHeight)
    {
        float scale = PixelsPerUnit * Zoom;
        float halfWidth = viewportWidth / scale * 0.5f;
        float halfHeight = viewportHeight / scale * 0.5f;

        var halfSize = new float2(halfWidth, halfHeight);

        return new Bounds2D(Position - halfSize, Position + halfSize);
    }

    public float2 ScreenToWorld(float2 screenPosition, int viewportWidth, int viewportHeight)
    {
        float scale = PixelsPerUnit * Zoom;

        float x = (screenPosition.X - viewportWidth * 0.5f) / scale;
        
        float y = (viewportHeight * 0.5f - screenPosition.Y) / scale;
        return Position + new float2(x, y);
    }

    public float2 WorldToScreen(float2 worldPosition, int viewportWidth, int viewportHeight)
    {
        float scale = PixelsPerUnit * Zoom;

        float2 relative = worldPosition - Position;

        float x = relative.X * scale + viewportWidth * 0.5f;
        float y= viewportHeight * 0.5f - relative.Y * scale;
        return new float2(x, y);
    }
    
    
}