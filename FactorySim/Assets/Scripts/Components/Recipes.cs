using System.Collections.Immutable;
using FactoryEngine;

namespace FactorySim;

public struct Recipes : IComponentData
{
    public ImmutableArray<uint> RecipeIds;

    public byte Unlocked;
}