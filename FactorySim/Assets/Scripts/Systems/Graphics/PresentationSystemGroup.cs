using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics;
using FactoryEngine.Graphics.Rendering;

namespace FactorySim;

[UpdateAfter(typeof(SimulationSystemGroup))]
internal sealed class PresentationSystemGroup : SystemGroup
{
    public override void Update(ref SystemState state)
    {
        GraphicsSystem graphics = state.GetSystem<PresentationSystemGroup, GraphicsSystem>();
        Renderer2D renderer = graphics.Renderer;
        int width = renderer.ViewportWidth;
        int height = renderer.ViewportHeight;

        if (width <= 0 || height <= 0)
            return;

        Camera2D camera = null;
        foreach (var (component, _) in SystemAPI.Query<RefRO<CameraComponent>, RefRO<PlayerCameraTag>>(ref state))
        {
            camera = component.ValueRO.Camera;
            break;
        }

        if (camera is null)
            return;

        var projection = camera.GetViewProjection(viewportWidth: width, viewportHeight: height);
        graphics.VisibleBounds = camera.GetVisibleBounds(width, height);
        bool wireframeEnabled = DebuRenderSystem.IsWireframeEnabled(ref state);
        using (graphics.BeginWireframe(wireframeEnabled))
        {
            renderer.Begin(projection);
            try
            {
                base.Update(ref state);
                DrawTileHighlight(camera, renderer, graphics.Tiles, width, height);
            }
            finally
            {
                renderer.End();
            }
        }
        if (Time.FrameCount % 120 == 0)
        {
            Console.WriteLine(
                $"FPS: {Time.FPS} |" +
                $"Frame: {state.DeltaTime * 1000f:F2} ms |" +
                $"Quads: {renderer.QuadCount:N0} | " +
                $"Draw calls: {renderer.DrawCalls:N0} | "+
                $"Entity count: {state.World.EntityCount}");
        }

        graphics.DrawGrid(projection);
        DrawPlayerState(ref state);
    }

    private void DrawTileHighlight(Camera2D camera, Renderer2D renderer, TileWorld tiles, int width, int height)
    {
        int2 position = MouseUtils.GetMouseCoordinates(camera, width, height);

        if(!tiles.TryGetTile(position.X,position.Y,out var tile))
            return;
        
        renderer.DrawRectangle(
            new float2(position.X, position.Y),
            float2.One,
            new float4(1f, 1f, 1f, 0.3f));
    }

    private static void DrawPlayerState(ref SystemState state)
    {
        foreach (var player in SystemAPI.Query<RefRO<PlayerState>>(ref state))
        {
            var viewport = ImGui.GetMainViewport();
            float2 position = viewport.Pos + new float2(12f, 12f);
            ImGui.GetForegroundDrawList(viewport).AddText(
                position,
                ImColor8.White,
                $"Player sate : {player.ValueRO.Value}");
            ImGui.GetForegroundDrawList(viewport).AddText(pos: position + new float2(0f,12f),ImColor8.White, $"Fps : {Time.FPS:N0}");
            break;
        }
    }

    
}