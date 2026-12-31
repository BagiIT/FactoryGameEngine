using FactoryEngine;

namespace FactorySim;

public sealed class WorldGenerator
{
    private readonly FastNoiseLite _terrainNoise;

    private readonly TerrainRule[] _terrainRules;

    public int Seed { get; }

    public WorldGenerator(WorldGenerationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ValidateSettings(settings);

        Seed = settings.Seed;

        _terrainRules =
            (TerrainRule[])settings.TerrainRules.Clone();

        _terrainNoise = new FastNoiseLite(Seed);

        _terrainNoise.SetNoiseType(
            settings.NoiseType);

        _terrainNoise.SetFrequency(
            settings.Frequency);

        _terrainNoise.SetFractalType(
            settings.FractalType);

        _terrainNoise.SetFractalOctaves(
            settings.Octaves);

        _terrainNoise.SetFractalLacunarity(
            settings.Lacunarity);

        _terrainNoise.SetFractalGain(
            settings.Gain);
    }

    internal void GenerateChunk(
        Chunk chunk,
        ChunkPosition position)
    {
        int size = chunk.Size;

        int startX = checked(position.X * size);
        int startY = checked(position.Y * size);

        for (int localY = 0; localY < size; localY++)
        {
            int worldY = startY + localY;

            for (int localX = 0; localX < size; localX++)
            {
                int worldX = startX + localX;

                ref Tile tile =
                    ref chunk.GetTileRef(localX, localY);

                tile.Terrain = GetTerrain(worldX, worldY);
            }
        }
    }

    public TerrainId GetTerrain(int worldX, int worldY)
    {
        float noise = GetTerrainNoise(worldX, worldY);

        return EvaluateTerrain(noise);
    }

    public float GetTerrainNoise(int worldX, int worldY)
    {
        float noise = _terrainNoise.GetNoise(
            worldX,
            worldY);

        return Math.Clamp(
            (noise + 1f) * 0.5f,
            0f,
            1f);
    }

    public TerrainId EvaluateTerrain(float noise)
    {
        foreach (var rule in _terrainRules)
        {
            if (rule.Matches(noise))
                return rule.Terrain;
        }

        throw new InvalidOperationException(
            $"No terrain rule matches noise value {noise}.");
    }

    private static void ValidateSettings(
        WorldGenerationSettings settings)
    {
        if (settings.TerrainRules == null ||
            settings.TerrainRules.Length == 0)
        {
            throw new InvalidOperationException(
                "At least one terrain rule is required.");
        }

        if (!float.IsFinite(settings.Frequency) ||
            settings.Frequency <= 0f)
        {
            throw new InvalidOperationException(
                "Frequency must be positive.");
        }

        if (settings.Octaves <= 0)
        {
            throw new InvalidOperationException(
                "At least one octave is required.");
        }

        if (!float.IsFinite(settings.Lacunarity) ||
            settings.Lacunarity <= 0f)
        {
            throw new InvalidOperationException(
                "Lacunarity must be positive.");
        }

        if (!float.IsFinite(settings.Gain))
        {
            throw new InvalidOperationException(
                "Gain must be finite.");
        }

        float previousMax = 0f;

        foreach (var rule in settings.TerrainRules)
        {
            if (!float.IsFinite(rule.MinThreshold) ||
                !float.IsFinite(rule.MaxThreshold) ||
                rule.MinThreshold < 0f ||
                rule.MaxThreshold > 1f ||
                rule.MinThreshold >= rule.MaxThreshold)
            {
                throw new InvalidOperationException(
                    $"Invalid thresholds for {rule.Terrain}.");
            }

            if (rule.MinThreshold != previousMax)
            {
                throw new InvalidOperationException(
                    $"Terrain rules contain a gap or overlap " +
                    $"before {rule.Terrain}.");
            }

            previousMax = rule.MaxThreshold;
        }

        if (previousMax != 1f)
        {
            throw new InvalidOperationException(
                "Terrain rules must cover the entire 0-1 range.");
        }
    }
}