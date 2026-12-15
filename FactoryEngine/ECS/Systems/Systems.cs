namespace FactoryEngine.ECS.Systems;

public interface ISystem
{
    void OnCreate(ref SystemState state){}
    void OnUpdate(ref SystemState state);
    
    void OnDestroy(ref  SystemState state){}
}

public abstract class SystemBase : ISystem
{
    public virtual  void OnCreate(ref SystemState state){}
    public abstract void OnUpdate(ref SystemState state);
    
    public virtual  void OnDestroy(ref  SystemState state){}
}