using Brutal.GlfwApi;
using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics;

namespace FactorySim;

[UpdateOrder(OrderFirst = true)]
public partial struct CameraSystem : ISystem
{
    private const float ZoomFactor = 1.15f;
    
    public void OnUpdate(ref SystemState state)
    {
        float scroll = Input.ScrollDelta;
        var direction = float2.Zero;

        if (Input.IsKeyDown(GlfwKey.W))
            direction.Y += 1f;
        if (Input.IsKeyDown(GlfwKey.S))
            direction.Y -= 1f;
        if (Input.IsKeyDown(GlfwKey.A))
            direction.X -= 1f;
        if (Input.IsKeyDown(GlfwKey.D))
            direction.X += 1f;

        if(direction != float2.Zero)
            direction = float2.Normalize(direction);

        foreach (var (component,_) in SystemAPI.Query<RefRW<CameraComponent>, RefRO<PlayerCameraTag>>(ref state))
        {
            Camera2D camera = component.ValueRW.Camera;
            if (scroll != 0)
            {
                camera.ZoomBy(MathF.Pow(ZoomFactor, scroll));
            }
            
            camera.Update(state.DeltaTime);
            camera.Move(direction, state.DeltaTime);
        }
    }
}