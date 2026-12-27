using System.Diagnostics;
using FactoryEngine;

namespace FactorySim;

public partial struct SmelterSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        long start = Stopwatch.GetTimestamp();
        
        /*state.World.ForEachComponentBatch<SmelterState, float>(state.DeltaTime,
            static (smelters, deltaTime) =>
            {
                for (int i = 0; i < smelters.Length; i++)
                {
                    smelters[i].ElapsedSeconds += deltaTime;
                }
            });*/

        foreach (var smelter in SystemAPI.Query<RefRW<SmelterState>>(ref state))
        {
            smelter.ValueRW.ElapsedSeconds += state.DeltaTime;
        }
        
        /*
        double elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        
        if(Time.FrameCount % 120 == 0)
            Console.WriteLine($"Smelter update took : {elapsedMs:F2} ms");*/
    }
}