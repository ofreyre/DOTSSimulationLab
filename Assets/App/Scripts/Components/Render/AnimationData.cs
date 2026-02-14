using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;

public struct AnimationData : IComponentData
{
    public int animationIndex;
    public int framesCount;
    public float frameDuration;
}
