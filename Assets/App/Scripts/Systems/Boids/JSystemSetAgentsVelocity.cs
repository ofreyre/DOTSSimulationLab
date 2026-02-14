using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

//[DisableAutoCreation]
[UpdateBefore(typeof(JSystemMove))]
public class JSystemSetAgentsVelocity : JobComponentSystem
{
    public static JSystemSetAgentsVelocity instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct SetAgentsVelocity : IJobForEach<VehicleVelocity, AccumulatedVelocity>
    {
        public float seekWeight;
        public float separateWeight;

        public void Execute([WriteOnly]ref VehicleVelocity velocity, [ReadOnly]ref AccumulatedVelocity accumulatedVelocity)
        {
            //velocity.Value += math.normalizesafe(vehicleSeek.Value * seekWeight + vehicleSeparate.Value * separateWeight) * vehicleLimits.maxSpeed;
            //velocity.Value += vehicleSeek.Value * seekWeight + vehicleSeparate.Value * vehicleSeparate.separationWeight;
            velocity.Value += accumulatedVelocity.Value;
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        var job = new SetAgentsVelocity()
        {
            seekWeight = 1f,
            separateWeight = 10f
        };
        return job.Schedule(this, inputDeps);
    }

    public static void Clear()
    {
    }
}
