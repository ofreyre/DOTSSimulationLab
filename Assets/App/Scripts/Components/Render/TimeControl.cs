using UnityEngine;
using Unity.Entities;

public struct TimeControl : IComponentData
{
    public float timeEnd;
    public int index;
}
