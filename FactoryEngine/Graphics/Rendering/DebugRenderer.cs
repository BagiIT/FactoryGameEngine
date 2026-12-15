using Brutal.GlfwApi;
using Brutal.OpenGlApi;
using FactorySim.Engine.Platform;

namespace FactorySim.Engine.Graphics.Rendering;

internal sealed class DebugRenderer
{
    private const GlFace FrontAndBack = (GlFace)0x0408;
    private static readonly GlEnum PolygonLine = (GlEnum)0x1B01;
    private static readonly GlEnum PolygonFill = (GlEnum)0x1B02;
    
    public WireframeScope BeginWireframe(bool enabled)
    {
        if (!enabled)
            return default;
        
        OpenGl.PolygonMode(FrontAndBack, PolygonLine);
        return new WireframeScope(restoreFill: true);
    }
    
    public readonly struct WireframeScope : IDisposable
    {
        private readonly bool _restoreFill;
        
        internal WireframeScope(bool restoreFill)
        {
            _restoreFill = restoreFill;
        }

        public void Dispose()
        {
            if(_restoreFill)
                OpenGl.PolygonMode(FrontAndBack, PolygonFill);
        }
    }
}