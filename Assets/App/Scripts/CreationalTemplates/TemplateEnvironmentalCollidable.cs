using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

public struct TemplateEnvironmentalCollidable
{
    public int renderDataIndex;
    public float life;
    public float separationRadius;
    public int4 destructionData;
    public Vector4 sprite;
    public float4 rectCollider;
    public float3 scale;
}
