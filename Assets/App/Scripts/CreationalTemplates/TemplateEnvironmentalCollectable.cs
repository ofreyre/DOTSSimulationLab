using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Transforms;

public struct TemplateEnvironmentalCollectable
{
    public COLLECTABLE_TYPE type;
    public int renderDataIndex;
    public Collectable collectable;
    public NonUniformScale scale;
    public Vector4 sprite;
    public int aundioIndex;
}
