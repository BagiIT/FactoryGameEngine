using System.Diagnostics;

namespace FactoryEngine.Core;

public static class Time
{
    private static readonly Stopwatch Clock = new();

    private static double _prevTime;
    
    public static float DeltaTime { get; private set; }

    public static double ElapsedTime => Clock.Elapsed.TotalSeconds;
    
    public static ulong FrameCount { get; private set; }

    public static float FPS => DeltaTime > 0f ? 1f / DeltaTime : 0f;

    public static void Initialize()
    {
        Clock.Restart();

        _prevTime = 0.0f;
        DeltaTime = 0f;
        FrameCount = 0;
    }

    public static void Update()
    {
        double currentTime = Clock.Elapsed.TotalSeconds;
        
        DeltaTime = (float)(currentTime - _prevTime);
        _prevTime = currentTime;

        FrameCount++;
    }
}