using System.Text.Json.Serialization;
using FactoryEngine;

namespace FactorySim;

[AssetType("item")]
public sealed class ItemDefinition : DataAsset
{
    public required uint ItemId;

    [Header("Visuals")]
    [Tooltip("Texture path relative to the Assets directory.")]
    public string Icon = string.Empty;

    [Header("Inventory")]
    public int MaxStack = 100;

    [Header("Placment")]
    public Guid? PlacePrefab;
    
    [JsonIgnore]
    public Entity PrefabEntity { get; internal set; }
}