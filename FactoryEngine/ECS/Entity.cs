using System.Diagnostics.CodeAnalysis;

namespace FactoryEngine;

public readonly struct Entity : IEquatable<Entity>
{
    public static Entity None => default;
    
    public EntityId Id { get; }
    public bool IsNone => Id.IsNone;

    internal Entity(EntityId id)
    {
        Id = id;
    }

    public bool Equals(Entity other) => Id.Equals(other.Id);

    public override bool Equals(object? obj) => obj is Entity other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.ToString();

    public static bool operator ==(Entity left, Entity right) => left.Equals(right);

    public static bool operator !=(Entity left, Entity right) => !left.Equals(right);
}