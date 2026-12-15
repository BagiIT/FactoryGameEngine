namespace FactoryEngine.ECS;

public readonly struct EntityId : IEquatable<EntityId>
{
    public static EntityId None => default;
    public uint Value { get; }
    public bool IsNone => Value == 0;

    public EntityId(uint value)
    {
        Value = value;
    }

    public bool Equals(EntityId other) => Value == other.Value;
    
    public override bool Equals(object? obj) => obj is EntityId other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value.ToString();
    
    public static bool operator ==(EntityId left,EntityId right) => left.Equals(right);
    
    public static bool operator !=(EntityId left, EntityId right) => !left.Equals(right);
}