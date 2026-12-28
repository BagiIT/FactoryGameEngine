namespace FactoryEngine;

[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class)]
public sealed class UpdateOrderAttribute : Attribute
{
    public bool OrderFirst { get; set; }
    public bool OrderLast { get; set; }
}

[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = true,Inherited = false)]
public sealed class UpdateBeforeAttribute : Attribute
{
    public Type Target { get; }

    public UpdateBeforeAttribute(Type target)
    {
        Target = target;
    }
}
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = true,Inherited = false)]
public sealed class UpdateAfterAttribute : Attribute
{
    public Type Target { get; }

    public UpdateAfterAttribute(Type target)
    {
        Target = target;
    }
}

[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class)]
public sealed class UpdateInGroupAttribute : Attribute
{
    public Type GroupType { get; }
    
    public UpdateInGroupAttribute(Type groupType)
    {
        GroupType = groupType;
    }
}


