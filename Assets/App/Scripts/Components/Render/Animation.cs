using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;

public struct Animation : IComponentData
{
    public int animationIndex;
    public int framesCount;
}
