using FactoryEngine.Graphics;

namespace FactoryEngine.Components;

public struct CameraComponent :IComponentData
{
    public Camera2D Camera;
}

public struct PlayerCameraTag : IComponentData{}


public struct CameraViewport : IComponentData
{
    public int Width;
    public int Height;
}