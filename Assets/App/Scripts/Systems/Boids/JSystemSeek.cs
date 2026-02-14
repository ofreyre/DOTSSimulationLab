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
//[UpdateBefore(typeof(JSystemSetAgentsVelocity))]
[UpdateBefore(typeof(JSystemSeparate))]
public class JSystemSeek : JobComponentSystem
{
    public static JSystemSeek instance;

    EntityQuery m_getPlayerEntityQuery;
    float m_cameraOffsetZ;

    protected override void OnCreate()
    {
        instance = this;
        m_getPlayerEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<TagManualSeek>(),
            ComponentType.ReadOnly<Translation>()
            );
    }

    protected override void OnStartRunning()
    {
        m_cameraOffsetZ = GameGlobals.MainCameraTransform.position.z;
        float3 playerPosition = GameGlobals.PlayerPosition;
        GameGlobals.MainCameraTransform.position = new Vector3(playerPosition.x, playerPosition.y, m_cameraOffsetZ);
    }

    [BurstCompile]
    [RequireComponentTag(typeof(TagAutoseek))]
    struct SeekTarget : IJobForEach<VehicleLimits, VehicleVelocity, Translation, AccumulatedVelocity>
    {
        public float3 target;

        public void Execute([ReadOnly]ref VehicleLimits limits, [ReadOnly]ref VehicleVelocity velocity, [ReadOnly]ref Translation location, [WriteOnly]ref AccumulatedVelocity accumulatedVelocity)
        {
            accumulatedVelocity.Value = float3.zero;
            float3 desired = target - location.Value;
            desired = math.normalizesafe(desired) * limits.maxSpeed;
            //desired = math.select(desired * limits.maxSpeed * math.sqrt(d2) * 0.25f, desired * limits.maxSpeed, d2 > 16f);

            float3 seek = desired - velocity.Value;
            //float sqrMag2 = seek.x * seek.x + seek.y * seek.y;
            float sqrMag2 = math.dot(seek, seek);
            if (sqrMag2 > limits.maxForce * limits.maxForce)
            {
                seek = math.normalizesafe(seek) * limits.maxForce;
            }
            seek.z = 0;
            accumulatedVelocity.Value = seek;
        }
    }

    [BurstCompile]
    [RequireComponentTag(typeof(TagManualSeek))]
    struct SeekManual : IJobForEach<VehicleLimits, VehicleVelocity, Translation, AccumulatedVelocity>
    {
        public float3 target;

        public void Execute([ReadOnly]ref VehicleLimits limits, [ReadOnly]ref VehicleVelocity velocity, [ReadOnly]ref Translation location, [WriteOnly]ref AccumulatedVelocity accumulatedVelocity)
        {
            float3 desired = target - location.Value;
            float d2 = math.dot(desired, desired);
            desired = math.normalizesafe(desired);

            if (d2 > 16f)
            {
                desired = desired * limits.maxSpeed;
            }
            else
            {
                desired = desired * limits.maxSpeed * math.sqrt(d2) / 4f;
            }

            float3 seek = desired - velocity.Value;
            //float sqrMag2 = seek.x * seek.x + seek.y * seek.y;
            float sqrMag2 = math.dot(seek, seek);
            if (sqrMag2 > limits.maxForce * limits.maxForce)
            {
                seek = math.normalizesafe(seek) * limits.maxForce;
            }
            seek.z = 0;
            accumulatedVelocity.Value = seek;
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float3 playerPosition = GameGlobals.PlayerPosition;
        var job = new SeekTarget() { target = playerPosition };
        JobHandle jh = job.Schedule(this, inputDeps);

        var job1 = new SeekManual() {
            target = SystemUserInput.instance.m_desirePosition
        };
        jh = job1.Schedule(this, jh);
        jh.Complete();

        if (!WeaponController.instance.m_shooting)
        {
            GameGlobals.MainCameraTransform.position = new Vector3(playerPosition.x, playerPosition.y, m_cameraOffsetZ);
        }

        return jh;
    }

    public static void Clear()
    {
    }

    protected override void OnDestroy()
    {
        Clear();
        base.OnDestroy();
    }
}