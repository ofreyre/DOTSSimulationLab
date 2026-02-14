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
[UpdateBefore(typeof(JSystemSpriteSheetAnimation))]
//[UpdateBefore(typeof(JSystemSpatialPartition))]
public class JSystemMove : JobComponentSystem
{
    public static JSystemMove instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct Move : IJobForEach<VehicleVelocity, Translation>
    {
        public float deltaTime;

        public void Execute([ReadOnly]ref VehicleVelocity velocity, ref Translation location)
        {
            location.Value += velocity.Value * deltaTime;
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        var job = new Move()
        {
            deltaTime = Time.DeltaTime
        };
        return job.Schedule(this, inputDeps);
    }

    public static void Clear()
    {
    }
}
