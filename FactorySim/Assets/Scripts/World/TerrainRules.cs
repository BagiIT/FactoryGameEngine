namespace FactorySim;

[Serializable]
public struct TerrainRule
{
    public TerrainId Terrain;

    public float MinThreshold;
    public float MaxThreshold;

    public TerrainRule(TerrainId terrain, float min_threshold, float max_threshold)
    {
        Terrain = terrain;
        
        MinThreshold = min_threshold;
        MaxThreshold = max_threshold;
    }

    public bool Matches(float value)
    {
        return value >= MinThreshold && (value < MaxThreshold || (MaxThreshold == 1f && value == 1f));
    }
}