using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public class JSystemApproximateEnemies : JobComponentSystem
{
    public static JSystemApproximateEnemies instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        Enabled = false;
    }

    [BurstCompile]
    [RequireComponentTag(typeof(TagAutoseek))]
    struct ApproximateTarget : IJobForEach<Translation>
    {
        [ReadOnly] public NativeHashMap<int, SpatialSeparate> spatialPartitionSeparateStatic;
        public float4 innerRect;
        public float4 outerRect;
        public float2 radius;
        public int spatialPartitionMultiplierY;
        public Unity.Mathematics.Random rnd;
        public int maxApproximations;
        int approximations;

        public void Execute(ref Translation location)
        {
            if (approximations < maxApproximations)
            {
                float3 pos = location.Value;
                if (pos.x < outerRect.x || pos.y < outerRect.y || pos.x > outerRect.z || pos.y > outerRect.w)
                {
                    float2 xy = rnd.NextFloat2(-radius, radius);
                    pos = new float3(math.select(innerRect.x + xy.x, innerRect.z + xy.x, xy.x > 0),
                        math.select(innerRect.y + xy.y, innerRect.w + xy.y, xy.y > 0), 0);
                    int key = (int)pos.x + (int)pos.y * spatialPartitionMultiplierY;
                    if (!spatialPartitionSeparateStatic.ContainsKey(key))
                    {
                        location.Value = pos;
                        approximations++;
                    }
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float2 radius = new float2(20, 20) * EnemiesCountController.instance.EnemiesCount / 5000;
        float orthographicSize = GameGlobals.MainCamera.orthographicSize;
        float aspect = GameGlobals.MainCamera.aspect;
        float4 innerRect = new float4(-orthographicSize * aspect - 0.5f,
            -orthographicSize - 2,
            orthographicSize * aspect + 0.5f,
            orthographicSize + 0.5f);

        float4 outerRect = new float4(-orthographicSize * aspect - 0.5f - radius.x,
            -orthographicSize - 2 - radius.y,
            orthographicSize * aspect + 0.5f + radius.x,
            orthographicSize + 0.5f) + radius.y;

        float3 cameraPos = GameGlobals.MainCamera.transform.position;
        float4 center = new float4(cameraPos.x, cameraPos.y, cameraPos.x, cameraPos.y);
        var job = new ApproximateTarget
        {
            spatialPartitionSeparateStatic = JSystemSeparate.m_spatialPartitionSeparateStatic,
            innerRect = center + innerRect,
            outerRect = center + outerRect,
            radius = radius,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            rnd = GameGlobals.Random,
            maxApproximations = 5000,
        };


        Enabled = false;
        return job.Schedule(this, inputDeps);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

    public static void Clear()
    {

    }
}
