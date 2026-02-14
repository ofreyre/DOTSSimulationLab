using Unity.Entities;

public struct NPCstate : IComponentData
{
    public int NPCindex;
    public int Value;
    public float endTime;
    public bool stopOnIdle;
}
