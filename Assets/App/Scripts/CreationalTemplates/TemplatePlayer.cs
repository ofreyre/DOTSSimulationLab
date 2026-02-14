using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

public class TemplatePlayer
{
    public int bodyRenderDataIndex;
    public int legsRenderDataIndex;
    public VehicleLimits vehicleLimits;
    public SeparationData separationData;
    public Life life;
    public NonUniformScale bodyScale;
    public NonUniformScale legsScale;
    public DestructionData destructionData;
    public AnimationData bodyAnimation;
    public AnimationData legsAnimation;
    public float3 bodyLocalPosition;
    public Vector4 bodyInitialAnimationFrame;
    public Vector4 legsInitialAnimationFrame;
    public RectCollider rectCollider;
    public SeparationRadius separationRadius;
    public AnimationData shadowAnimationData;
    public Vector4 shadowInitialAnimationFrame;
    public NonUniformScale shadowScale;
    public float3 shadowOffset;
}
