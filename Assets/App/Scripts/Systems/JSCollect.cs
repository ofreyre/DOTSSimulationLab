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
[UpdateAfter(typeof(JSpatialPartitionCollectables))]
public class JSCollect : JobComponentSystem
{
    public static JSCollect instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct CheckCollection : IJob
    {
        [ReadOnly] public NativeMultiHashMap<int, SpatialPartitionCollectable> quadrants;
        [WriteOnly] public NativeMultiHashMap<int, DestroyData>.ParallelWriter collected;
        public int TODESTROY_COLLECTABLE;
        public int playerKey;
        public float3 playerPosition;
        public float collisionRadius2;

        public void Execute()
        {
            SpatialPartitionCollectable spatialPartitionData;
            NativeMultiHashMapIterator<int> quadrantsIterator;
            if (quadrants.TryGetFirstValue(playerKey, out spatialPartitionData, out quadrantsIterator))
            {
                do
                {
                    if (math.distancesq(spatialPartitionData.location, playerPosition) < collisionRadius2)
                    {
                        collected.Add(
                            TODESTROY_COLLECTABLE,
                            new DestroyData {
                                entity = spatialPartitionData.entity,
                                location = spatialPartitionData.location
                            });
                    }
                } while (quadrants.TryGetNextValue(out spatialPartitionData, ref quadrantsIterator));
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float collisionRadius = GameGlobals.PlayerCollisionRadius;
        var job = new CheckCollection()
        {
            quadrants = JSpatialPartitionCollectables.m_quadrants,
            collected = SystemDestroy.instance.m_toDestroy.AsParallelWriter(),
            TODESTROY_COLLECTABLE = SystemDestroy.TODESTROY_COLLECTABLE,
            playerKey = GameGlobals.PlayerSpatialPartitionKey,
            playerPosition = GameGlobals.PlayerPosition,
            collisionRadius2 = collisionRadius * collisionRadius
        };
        var jh = job.Schedule(inputDeps);
        jh.Complete();
        return jh;
    }

    public static void Clear()
    {
    }

}
