using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

public struct TemplateSimpleNPC
{
    public int renderDataIndex;
    public TemplateIndex templateIndex;
    public float maxForceMin, maxForceMax;
    public float maxSpeedMin, maxSpeedMax;
    public SeparationData separationData;
    public VehicleLimits vehicleLimits;
    public Life life;
    public float intrinsicSeparationWeight;
    public Damage damage;
    public NonUniformScale scale;
    public DestructionData destructionData;
    public AnimationData animation;
    public Vector4 initialAnimationFrame;
    public RectCollider rectCollider;
    public SeparationRadius separationRadius;
    public AnimationData shadowAnimationData;
    public Vector4 shadowInitialAnimationFrame;
    public NonUniformScale shadowScale;
    public float3 shadowOffset;
}
