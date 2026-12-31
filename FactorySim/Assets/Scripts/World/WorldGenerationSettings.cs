namespace FactorySim;

public sealed class WorldGenerationSettings
{
    public int Seed = 12345;

    public float Frequency = 0.015f;

    public int Octaves = 4;

    public float Lacunarity = 2f;

    public float Gain = 0.5f;


    public FastNoiseLite.NoiseType NoiseType = FastNoiseLite.NoiseType.OpenSimplex2;

    public FastNoiseLite.FractalType FractalType = FastNoiseLite.FractalType.FBm;

    public TerrainRule[] TerrainRules =
    [
        new TerrainRule(
            TerrainId.Grass,
            0.00f,
            0.55f),

        new TerrainRule(
            TerrainId.Dirt,
            0.55f,
            0.68f),

        new TerrainRule(
            TerrainId.Stone,
            0.68f,
            1.00f)
    ];
}