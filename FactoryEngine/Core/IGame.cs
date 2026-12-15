using FactoryEngine.Graphics.Rendering;

namespace FactoryEngine;

public interface IGame : IDisposable
{
    Renderer2D Renderer { get; }
    void Initialize();
    void Update(float deltaTime, Renderer2D renderer);
    void Render();
}