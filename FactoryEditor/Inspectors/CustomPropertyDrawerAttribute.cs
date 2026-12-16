namespace FactorySim.Editor;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
internal sealed class CustomPropertyDrawerAttribute(Type type) : Attribute
{
    public Type Target { get; } = type;
    
}