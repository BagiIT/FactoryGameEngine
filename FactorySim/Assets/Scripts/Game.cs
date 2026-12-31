using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics;
using FactoryEngine.Graphics.Rendering;

namespace FactorySim;

public sealed class Game : IGame
{
    private const int ChunkSize = 32;
    private const int CunksPerAxis = 32;
    private const int PlayerInventorySize = 40;

    private readonly TileWorld _world = new(chunkSize: ChunkSize, settings: new WorldGenerationSettings
    {
        Seed = Random.Shared.Next(),
        Frequency = 0.015f,
        Octaves = 4,
        Lacunarity = 2f,
        Gain = 0.5f
    });
    
    
    private readonly EntityWorld _entities = new();
    private readonly SystemGroup _rootSystems = new();
    private SystemState _systemState;
    private EntityId _cameraEntity;

    private bool _initialized;
    private bool _disposed;


    public Renderer2D Renderer => _systemState.GetSystem<PresentationSystemGroup, GraphicsSystem>().Renderer;
    
    public void Initialize()
    {
        if (_initialized)
            throw new InvalidOperationException("Game is already inialized.");
        
        ObjectDisposedException.ThrowIf(_disposed,this);

        InitializeWorld();

        CreateWorldEnitty();

        CreateCameraEntity();

        CreateBuildRequestEntity();

        CreatePlayerEntity();

        InitializeSystems();

        _initialized = true;
    }

    private void InitializeSystems()
    {
        _systemState = new SystemState(
            _entities,
            _rootSystems);

        _rootSystems.Add(new PrefabBakingSystem(
            typeof(Game).Assembly,
            Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "Prefabs")));

        _rootSystems.Discover<SimulationSystemGroup>(
            typeof(ISystem).Assembly,
            typeof(Game).Assembly);

        try
        {
            _rootSystems.Initialize(ref _systemState);
        }
        catch
        {
            _rootSystems.Shutdown(ref _systemState);
            throw;
        }
    }

    private void CreatePlayerEntity()
    {
        EntityId player = _entities.Create();
        
        _entities.Set(player, new PlayerTag());
        _entities.Set(player, new PlayerMouseData
        {
            HoverEntity = EntityId.None,
            MouseInWorldPos = float2.Zero,
            TilePos = new int2(0,0)
        });
        _entities.Set(player,new PlayerState
        {
            Value = (byte)PlayerStates.None
        });
        
        _entities.Set(player, new Inventory(PlayerInventorySize));
        _entities.Set(player, new InventoryInteraction
        {
            SelectedSlot = -1,
            DragSourceSlot = -1,
            
            DragAmount = 0,
            DragItemId = 0,
            
            IsDragging = false,
            IsSplitting =  false,
            
            IsOpen = false
        });
    }

    private void CreateBuildRequestEntity()
    {
        EntityId entity = _entities.Create();
        _entities.Set(entity, new BuildRequests
        {
            Pending = new Queue<BuildRequest>()
        });
    }

    private void CreateCameraEntity()
    { 
        _cameraEntity = _entities.Create();
        
        _entities.Set(_cameraEntity, new CameraComponent
        {
            Camera = new Camera2D
            {
                Position = new float2(20f,12f)
            }
        });
        _entities.Set(_cameraEntity, new CameraViewport());
        _entities.Set(_cameraEntity,new PlayerCameraTag());
    }

    private void CreateWorldEnitty()
    {
        EntityId entity = _entities.Create();
        
        _entities.Set(entity, new TileMap
        {
            World = _world
        });
    }

    private void InitializeWorld()
    {
        Console.WriteLine($"World seed: {_world.Seed}");
        
        const int firstChunk = -(CunksPerAxis / 2);
        const int endChunk = firstChunk + CunksPerAxis;

        for (int chunkY = firstChunk; chunkY < endChunk; chunkY++)
        {
            for (int chunkX = firstChunk; chunkX < endChunk; chunkX++)
            {
                _world.LoadChunk(chunkX, chunkY);
            }
        }
    }

    public void Update(float deltaTime, Renderer2D renderer)
    {
        _systemState.DeltaTime = deltaTime;
    }

    public void Render()
    {
        Renderer2D renderer = Renderer;
        ref CameraViewport viewport = ref _entities.GetRef<CameraViewport>(_cameraEntity);
        viewport.Width = renderer.ViewportWidth;
        viewport.Height = renderer.ViewportHeight;
        
        _rootSystems.Update(ref _systemState);
    }
    
    public void Dispose()
    {
        if (_disposed)
            return;

        if (_initialized)
        {
            _rootSystems.Shutdown(ref _systemState);
        }

        _disposed = true;
    }
}