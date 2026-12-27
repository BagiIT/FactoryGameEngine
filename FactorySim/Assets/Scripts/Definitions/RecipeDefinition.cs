using FactoryEngine;

namespace FactorySim;

[AssetType("recipe")]
public sealed class RecipeDefinition : DataAsset
{
    public required uint RecipeId;

    [Header("Production")]
    public required float Seconds;

    [Header("Ingredients")]
    public required Ingredient[] Inputs;
    
    [Header("Products")]
    public required Ingredient[] Outputs;
}

public struct Ingredient
{
    public uint ItemId;
    public int Amount;
}