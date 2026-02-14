using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;

public struct RenderFrameData : IComponentData
{
    public float offsetZ;
    public Vector4 frame;
    public Matrix4x4 matrix;
    public bool flipX;
    public float renderZ;
}
