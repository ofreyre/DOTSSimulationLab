using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum COLLECTABLE_TYPE
{
    projectile00,
    projectile01,
    projectile02,
    projectile03,
    projectile04,
    projectile05,
    life,
    lifeMax,
    speed,
    invensibility
}

public class CollectableSettings : StaticObjectRenderSettings
{
    public COLLECTABLE_TYPE type;
    public float amount;
    public float widthColliderScale = 1;
    public AudioClip soundFX; 
}
