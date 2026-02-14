using Unity.Entities;
using UnityEngine;
using Unity.Mathematics;
using System;

public struct SpriteSheet : ISharedComponentData, IEquatable<SpriteSheet>
{
    public Mesh mesh;
    public Material material;
    public int hashCode;
    //public float separationRadius;

    public bool Equals(SpriteSheet other)
    {
        return other.hashCode == hashCode;
    }

    public override int GetHashCode()
    {
        return hashCode;
    }
}
