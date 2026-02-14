using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimpleNPCsettings : ScriptableObject
{
    public float maxForceMin, maxForceMax;
    public float maxSpeedMin, maxSpeedMax;
    public float separationRadius;
    public int separationGroup = 1;
    public int separationGroups = 1;
    public float intrinsicSeparationWeight;
    public float intrinsicAvoidanceWeight;
    public float life;
    public float scale;
    public float damage;
    public Vector2 collisionScale;
    public SpriteAnimation animation;
    public SpriteAnimation shadow;
    public Vector2 shadowScale = new Vector2(1, 1.2f);
    public Vector3 shadowOffset = new Vector3(0, -0.5f, 0);
}
