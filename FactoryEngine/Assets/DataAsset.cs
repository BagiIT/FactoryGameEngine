using System.Text.Json.Serialization;

namespace FactoryEngine;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AssetTypeAttribute : Attribute
{
    public string Key { get; }
    public AssetTypeAttribute(string key)
    {
        Key = key;
    }
}

public abstract class DataAsset
{
    [JsonIgnore]
    public Guid Id { get; internal set; }

    [JsonIgnore] public string Name { get; internal set; } = "";
}