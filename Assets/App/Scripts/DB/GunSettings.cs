using System;
using UnityEngine;

[Serializable]
public struct GunSettings
{
    public Sprite sprite;
    public Vector3 localPosition;
    public float scale;
    public ProjectileSettings projectile;
    public Vector3 projectileLocalOrigin;
}
