using Unity.Transforms;
using UnityEngine;
using Unity.Mathematics;

public struct TemplateGun
{
    public int renderDataIndex;
    public NonUniformScale scale;
    public Vector4 sprite;
    public float3 localPosition;
    public float3 projectileLocalOrigin;
}
