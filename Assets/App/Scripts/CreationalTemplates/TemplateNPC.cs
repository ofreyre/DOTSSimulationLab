using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

public struct NPCstateTemplate
{
    public Animation animation;
    public float duration;
}

public struct TemplateNPC
{
    public int renderDataIndex;
    public float maxForceMin, maxForceMax;
    public float maxSpeedMin, maxSpeedMax;
    public SeparationData separationData;
    public Life life;
    public Damage damage;
    public NonUniformScale scale;
    public DestructionData destructionData;
    public Vector4 initialAnimationFrame;
    public NPCstate state;
    public RectCollider rectCollider;
    public SeparationRadius separationRadius;
    public AnimationData shadowAnimationData;
    public Vector4 shadowInitialAnimationFrame;
    public NonUniformScale shadowScale;
    public float3 shadowOffset;
}
