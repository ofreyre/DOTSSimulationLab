using Unity.Entities;

public struct Collectable : IComponentData
{
    public COLLECTABLE_TYPE type;
    public int amount;
    public int index;
}
