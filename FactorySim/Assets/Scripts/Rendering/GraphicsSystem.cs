using System.Runtime.InteropServices;
using Brutal.Numerics;
using Brutal.OpenGlApi;
using FactoryEngine;
using FactoryEngine.Graphics;
using FactoryEngine.Graphics.Rendering;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactorySim;

[UpdateInGroup(typeof(PresentationSystemGroup))]
[UpdateOrder(OrderFirst = true)]
public sealed class GraphicsSystem : SystemBase
{
    private TextureAtlas<TerrainTextureId>? _terrainAtls;
    private TextureAtlas<BuildingTextureId>? _buildingAtls;
    
    private TerrainRenderer? _terrain;
    private GridRenderer? _grid;
    private DebugRenderer? _debugRenderer;

    private Renderer2D? _renderer;

    public Renderer2D? Renderer =>
        _renderer ?? throw new InvalidOperationException("GraphicsSystem has not been inialized");
    
    public TileWorld Tiles { get; private set; } = null!;
    public TextureRegion BuildingRegion { get; private set; } = default!;
    public Bounds2D VisibleBounds { get; set; } = default!;

    private DebugRenderer DebugDraw => _debugRenderer ??
                                       throw new InvalidOperationException(
                                           "GraphicsSystem.OnCreate must run before rendering.");
    

    public override void OnCreate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<TileMap>(ref state, out var map))
            throw new InvalidOperationException("Create one TileMap before starting graphics;");

        Tiles = map.World;

        try
        {
            _renderer = new Renderer2D();

            string assetRoot = Path.Combine(AppContext.BaseDirectory, "Assets");

            InitializeTerrain(assetRoot);

            InitializeBuildings(assetRoot);

            InitializeGrid();

            _debugRenderer = new DebugRenderer();

            LogOpenGlRenderer();
            
            /*
            var terrainBuilder = new TextureAtlasBuilder<TerrainTextureId>();
            foreach (var (id, path) in TextureRegistry.Terrain)
            {
                terrainBuilder.Add(id, Path.Combine(assetRoot, path));
            }

            _terrainAtls = terrainBuilder.Build();
            _terrain = new TerrainRenderer(Tiles, _terrainAtls);

            var buildingBuidler = new TextureAtlasBuilder<BuildingTextureId>();
            foreach (var (id, path) in TextureRegistry.Buildings)
            {
                buildingBuidler.Add(id, Path.Combine(assetRoot, path));
            }

            _buildingAtls = buildingBuidler.Build();
            BuildingRegion = _buildingAtls.GetRegion(BuildingTextureId.Smelter);

            _grid = new GridRenderer(Tiles.Width, Tiles.Height, Tiles.ChunkSize)
            {
                Origin = new float2(Tiles.MinX,Tiles.MinY)
            };

            _debugRenderer = new DebugRenderer();
            
            LogOpenGlRenderer();*/
        }
        catch
        {
            OnDestroy(ref state);
            throw;
        }
        
    }

    private void InitializeGrid()
    {
        _grid = new GridRenderer(Tiles.Width, Tiles.Height, Tiles.ChunkSize)
        {
            Origin = new float2(Tiles.MinX, Tiles.MinY),
        };
    }

    private void InitializeBuildings(string assetRoot)
    {
        var builder = new TextureAtlasBuilder<BuildingTextureId>();
        foreach (var (id, path) in TextureRegistry.Buildings)
        {
            builder.Add(id, Path.Combine(assetRoot, path));
        }

        _buildingAtls = builder.Build();
        BuildingRegion = _buildingAtls.GetRegion(BuildingTextureId.Smelter);
    }

    private void InitializeTerrain(string assetRoot)
    {
        var builder = new TextureAtlasBuilder<TerrainTextureId>();
        foreach (var (id,path) in TextureRegistry.Terrain)
        {
            builder.Add(id, Path.Combine(assetRoot, path));
        }

        _terrainAtls = builder.Build();
        _terrain = new TerrainRenderer(Tiles, _terrainAtls);
    }

    public override void OnUpdate(ref SystemState state)
    {
        _terrain!.Draw(Renderer, VisibleBounds);
    }

    public override void OnDestroy(ref SystemState state)
    {
        _grid?.Dispose();
        _grid = null;
        
        _terrain?.Dispose();
        _terrain = null;
        
        _buildingAtls?.Dispose();
        _buildingAtls = null;
        
        _terrainAtls?.Dispose();
        _terrainAtls = null;
        
        _renderer?.Dispose();
        _renderer = null;

        _debugRenderer = null;

        BuildingRegion = default;
    }

    public void DrawGrid(float4x4 projection)
    {
        _grid?.Render(projection);
    }

    internal DebugRenderer.WireframeScope BeginWireframe(bool enabled)
    {
        return DebugDraw.BeginWireframe(enabled);
    }

    private static unsafe void LogOpenGlRenderer()
    {
        GlEnum RendererName = (GlEnum)0x1F01;

        string? renderer = Marshal.PtrToStringAnsi(
            (nint)OpenGl.GetString(RendererName));
        
        Console.WriteLine($"OpenGl renderer: {renderer ?? "<unavailiable>"}");
        Console.WriteLine($"Executable: {Environment.ProcessPath}");
    }
    public TextureRegion GetBuildingRegion(BuildingTextureId texture)
    {
        return _buildingAtls.GetRegion(texture);
    }
}