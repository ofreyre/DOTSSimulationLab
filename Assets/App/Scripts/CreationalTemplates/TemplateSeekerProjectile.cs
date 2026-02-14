using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

public class TemplateSeekerProjectile
{
    public int renderDataIndex;
    public float lifeTime;
    public Damage damage;
    public CircleCollider circleCollider;
    public Life life;
    public NonUniformScale scale;
    public int2 destructionData; //destroy or die (0 or 1), explosionID
    public AnimationData animation;
    public Vector4 initialAnimationFrame;
    public int aundioIndex;
    public float maxForceMin, maxForceMax;
    public float maxSpeedMin, maxSpeedMax;
}
