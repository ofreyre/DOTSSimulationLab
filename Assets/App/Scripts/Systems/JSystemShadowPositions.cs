using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Collections.LowLevel.Unsafe;

//[DisableAutoCreation]
//[UpdateAfter(typeof(JSystemSpatialPartition))]
[UpdateBefore(typeof(JSystemSpriteSheetAnimation))]
public class JSystemShadowPositions : JobComponentSystem
{
    public static JSystemShadowPositions instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;

    }

    struct FillPositionsHashMap : IJobForEach<Translation, ShadowChild>
    {
        public NativeHashMap<Entity, float3>.ParallelWriter npcPositions;

        public void Execute([ReadOnly]ref Translation ts, [ReadOnly]ref ShadowChild shadowChild)
        {
            npcPositions.TryAdd(shadowChild.Value, ts.Value);
        }
    }

    struct SetShadowsPosition : IJobForEachWithEntity<Translation, LocalPosition>
    {
        [ReadOnly] public NativeHashMap<Entity, float3> npcPositions;

        public void Execute(Entity entity, int index, ref Translation ts, [ReadOnly]ref LocalPosition localPosition)
        {
            float3 npcPosition;
            if (npcPositions.TryGetValue(entity, out npcPosition))
            {
                ts.Value = npcPosition + localPosition.Value;
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        int capacity = GetEntityQuery(ComponentType.ReadOnly<ShadowChild>()).CalculateEntityCount();
        NativeHashMap<Entity, float3> shadowPrePositions = new NativeHashMap<Entity, float3>(capacity, Allocator.TempJob);

        var job1 = new FillPositionsHashMap
        {
            npcPositions = shadowPrePositions.AsParallelWriter()
        };
        var jh = job1.Schedule(this, inputDeps);

        var job2 = new SetShadowsPosition
        {
            npcPositions = shadowPrePositions,
        };
        jh = job2.Schedule(this, jh);
        jh.Complete();
        shadowPrePositions.Dispose();

        return jh;
    }

    public static void Clear()
    {
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
