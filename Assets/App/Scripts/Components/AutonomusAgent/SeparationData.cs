using Unity.Entities;

public struct SeparationData : IComponentData
{
    public float intrinsicSeparationWeight;
    public float intrinsicAvoidanceWeight;
    public int separationGroup; //My group
    public int separationGroups; //Which groups apply separation to me
}
