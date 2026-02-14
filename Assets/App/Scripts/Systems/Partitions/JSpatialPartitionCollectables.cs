using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public struct SpatialPartitionCollectable
{
    public float3 location;
    public Entity entity;
}

//[DisableAutoCreation]
public class JSpatialPartitionCollectables : JobComponentSystem
{
    public static JSpatialPartitionCollectables instance;
    public static NativeMultiHashMap<int, SpatialPartitionCollectable> m_quadrants;

    protected override void OnCreate()
    {
        instance = this;
        m_quadrants = new NativeMultiHashMap<int, SpatialPartitionCollectable>(0, Allocator.Persistent);
    }

    [BurstCompile]
    [RequireComponentTag(typeof(TagCollectable))]
    struct SetSpatialPartition : IJobForEachWithEntity<Translation, RenderFrameData>
    {
        public NativeMultiHashMap<int, SpatialPartitionCollectable>.ParallelWriter quadrants;
        public float spaceChunkLength;
        public int spatialPartitionMultiplierY;

        public void Execute(Entity entity, int index, [ReadOnly]ref Translation location, [ReadOnly]ref RenderFrameData renderFrameData)
        {
            int y = (int)(location.Value.y / spaceChunkLength);
            quadrants.Add((int)(location.Value.x / spaceChunkLength) + y * spatialPartitionMultiplierY,
               new SpatialPartitionCollectable
               {
                   location = location.Value,
                   entity = entity
               });
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        EntityQuery elements = GetEntityQuery(
            ComponentType.ReadOnly<TagCollectable>(),
            ComponentType.ReadOnly<Translation>()
            );
        m_quadrants.Clear();
        int elementsCount = elements.CalculateEntityCount();
        if (elementsCount > m_quadrants.Capacity)
        {
            m_quadrants.Capacity = elementsCount;
        }

        var job1 = new SetSpatialPartition()
        {
            quadrants = m_quadrants.AsParallelWriter(),
            spaceChunkLength = GameGlobals.instance.m_spaceChunkLength,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY
        };
        var jh = job1.Schedule(this, inputDeps);
        jh.Complete();

        //Disable after calculated spacial partition of collectables because they are static
        //Only need to calculate again when one or more are collected;
        Enabled = false;
        return jh;
    }

    public static void Clear()
    {
        if (m_quadrants.IsCreated)
        {
            m_quadrants.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        Clear();
        base.OnDestroy();
    }
}
