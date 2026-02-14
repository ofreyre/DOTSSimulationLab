using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;


[UpdateAfter(typeof(JSystemSetAgentsVelocity))]
[UpdateBefore(typeof(JSystemSpriteSheetAnimation))]
public class JSystemLookAtVelocity : JobComponentSystem
{
    public static JSystemLookAtVelocity instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    [RequireComponentTag(typeof(TagLookAtVehicleVelocity))]
    struct LookAtVelocity : IJobForEach<VehicleVelocity, Rotation>
    {
        public void Execute([ReadOnly]ref VehicleVelocity velocity, ref Rotation rotation)
        {
            rotation.Value = Quaternion.AngleAxis(math.atan2(velocity.Value.y, velocity.Value.x) * Mathf.Rad2Deg, Vector3.forward);
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        var job = new LookAtVelocity();
        var jh = job.Schedule(this, inputDeps);
        return jh;
    }

    public static void Clear()
    { }
}
