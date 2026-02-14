using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public struct ContactDamageData {
    public float3 location;
    public float4 collider;
    public float damage;
}

//[DisableAutoCreation]
//[UpdateBefore(typeof(JSystemPrerender))]
[UpdateAfter(typeof(JSystemSpatialPartition))]
public class JSystemPlayerDamage : JobComponentSystem
{
    public static JSystemPlayerDamage instance;
    //public static NativeMultiHashMap<int, ContactDamageData> contactDamages;
    public static NativeList<ContactDamageData> contactDamages;

    NativeArray<float> m_totalDamage;
    float4 playerRectCollider;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        //contactDamages = new NativeMultiHashMap<int, ContactDamageData>(50, Allocator.Persistent);
        contactDamages = new NativeList<ContactDamageData>(1000, Allocator.Persistent);
        m_totalDamage = new NativeArray<float>(1, Allocator.Persistent);
    }

    protected override void OnStartRunning()
    {
        base.OnStartRunning();
        playerRectCollider = GameGlobals.EntityManager.GetComponentData<RectCollider>(GameGlobals.Player).Value;
    }

    /*
    [BurstCompile]
    [RequireComponentTag(typeof(TagManualSeek))]
    struct SetDamage : IJobForEach<RectCollider, Translation, Life, DestructionData>
    {
        [ReadOnly] public NativeMultiHashMap<int, SpatialDamage> quadrants;
        public float spaceChunkLength;
        public int spatialPartitionMultiplierY;
        public float damage;

        public void Execute([ReadOnly]ref RectCollider rectCollider, [ReadOnly]ref Translation location, ref Life life,
            [ReadOnly]ref DestructionData destructionData)
        {
            SpatialDamage spatialDamageData;
            NativeMultiHashMapIterator<int> quadrantsIterator;
            int quadrantKey = (int)(location.Value.x / spaceChunkLength) + (int)(location.Value.y / spaceChunkLength) * spatialPartitionMultiplierY;
            if (quadrants.TryGetFirstValue(quadrantKey, out spatialDamageData, out quadrantsIterator))
            {
                do
                {
                    if (spatialDamageData.team == 2)
                    {
                        float4 boidCollider = spatialDamageData.rectCollider;
                        float3 boidLocation = spatialDamageData.location;
                        if (boidLocation.x + boidCollider.x <= location.Value.x + rectCollider.Value.z &&
                            boidLocation.x + boidCollider.z >= location.Value.x + rectCollider.Value.x &&
                            boidLocation.y + boidCollider.y <= location.Value.y + rectCollider.Value.w &&
                            boidLocation.y + boidCollider.w >= location.Value.y + rectCollider.Value.y)
                        {
                            life.Value -= damage;
                        }
                    }
                } while (quadrants.TryGetNextValue(out spatialDamageData, ref quadrantsIterator));
            }
        }
    }
    */

    /*[BurstCompile]
    struct ApplyContactDamage : IJobNativeMultiHashMapVisitKeyValue<int, ContactDamageData>
    {
        public NativeArray<float> totalDamage;
        public float3 playerPosition;
        public float4 playerCollider;
        public void ExecuteNext(int key, ContactDamageData contactDamageData)
        {
            if (contactDamageData.location.x + contactDamageData.collider.x <= playerPosition.x + playerCollider.z &&
                contactDamageData.location.x + contactDamageData.collider.z >= playerPosition.x + playerCollider.x &&
                contactDamageData.location.y + contactDamageData.collider.y <= playerPosition.y + playerCollider.w &&
                contactDamageData.location.y + contactDamageData.collider.w >= playerPosition.y + playerCollider.y)
            {
                totalDamage[0] += contactDamageData.damage;
            }

        }
    }*/

    /*[BurstCompile]
    struct ApplyContactDamage : IJobParallelFor
    {
        [ReadOnly] public NativeList<ContactDamageData> contactDamages;
        public NativeArray<float> totalDamage;
        public float3 playerPosition;
        public float4 playerCollider;
        public void Execute(int index)
        {
            ContactDamageData contactDamageData = contactDamages[index];
            if (contactDamageData.location.x + contactDamageData.collider.x <= playerPosition.x + playerCollider.z &&
                contactDamageData.location.x + contactDamageData.collider.z >= playerPosition.x + playerCollider.x &&
                contactDamageData.location.y + contactDamageData.collider.y <= playerPosition.y + playerCollider.w &&
                contactDamageData.location.y + contactDamageData.collider.w >= playerPosition.y + playerCollider.y)
            {
                totalDamage[0] += contactDamageData.damage;
            }

        }
    }*/

    [BurstCompile]
    struct ApplyContactDamage : IJob
    {
        [ReadOnly] public NativeList<ContactDamageData> contactDamages;
        public NativeArray<float> totalDamage;
        public float3 playerPosition;
        public float4 playerCollider;
        public void Execute()
        {
            for (int index = 0; index < contactDamages.Length; index++)
            {
                ContactDamageData contactDamageData = contactDamages[index];
                if (contactDamageData.location.x + contactDamageData.collider.x <= playerPosition.x + playerCollider.z &&
                    contactDamageData.location.x + contactDamageData.collider.z >= playerPosition.x + playerCollider.x &&
                    contactDamageData.location.y + contactDamageData.collider.y <= playerPosition.y + playerCollider.w &&
                    contactDamageData.location.y + contactDamageData.collider.w >= playerPosition.y + playerCollider.y)
                {
                    totalDamage[0] += contactDamageData.damage;
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        
        m_totalDamage[0] = 0;
        /*
        var job = new ApplyContactDamage
        {
            totalDamage = m_totalDamage,
            playerPosition = GameGlobals.PlayerPosition,
            playerCollider = playerRectCollider
        };
        JobHandle jh = job.Schedule(contactDamages, 8, inputDeps);
        jh.Complete();*/

        /*var job = new ApplyContactDamage
        {
            contactDamages = contactDamages,
            totalDamage = m_totalDamage,
            playerPosition = GameGlobals.PlayerPosition,
            playerCollider = playerRectCollider
        };
        JobHandle jh = job.Schedule(contactDamages.Length, 20, inputDeps);
        */

        var job = new ApplyContactDamage
        {
            contactDamages = contactDamages,
            totalDamage = m_totalDamage,
            playerPosition = GameGlobals.PlayerPosition,
            playerCollider = playerRectCollider
        };
        JobHandle jh = job.Schedule(inputDeps);
        jh.Complete();

        if (m_totalDamage[0] > 0)
        {
            PlayerLifeController.instance.Value -= m_totalDamage[0];
        }
        
        //PlayerLifeController.instance.UpdateLife();
        return jh;
    }

    public static void Clear()
    {
        if (contactDamages.IsCreated)
        {
            contactDamages.Dispose();
        }
        if (instance.m_totalDamage.IsCreated)
        {
            instance.m_totalDamage.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        Clear();
    }
}
