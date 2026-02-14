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

public struct SpatialSeparate
{
    public float3 location;
    public float separationRadius;
    public float separationWeight;
    public int separationGroups;
}

public struct SpatialDamage
{
    public Entity entity;
    public float3 location;
    public float4 rectCollider;
    public float life;
    public int destructionType;
    public int team;
    public int isEnemy;
    public int damage;
}

public struct SpatialRender
{
    public float3 location;
    public float renderZ;
    public int renderDataIndex;
    public Matrix4x4 matrix;
    public Vector4 frame;
}

//[DisableAutoCreation]
[UpdateBefore(typeof(JSystemPrerender))]
public class JSystemSpatialPartition : JobComponentSystem
{
    public static JSystemSpatialPartition instance;

    //Separation for all boids, then variable length
    public static NativeMultiHashMap<int, SpatialSeparate> m_spatialPartitionSeparate;

    //Damage for entities "near" screen, then fixed length
    public static NativeMultiHashMap<int, SpatialDamage> m_spatialPartitionDamage;

    //Render for entities "near" screen, then fixed length
    public static NativeMultiHashMap<int, SpatialRender> m_spatialPartitionRender;

    /*
     * Populated by:
     *  WoodsGenerator
     * 
     * Contributes to:
     *  m_spatialPartitionDamage
     *  
     * Changes:
     *  Only by entity destruction on SystemDestroy
    */
    public static NativeHashMap<int, SpatialDamage> m_spacialPartitionDamageStatic;

    /*
     * Populated by:
     *  WoodsGenerator
     *  CollectablesGenerator
     * 
     * Contributes to:
     *  m_spatialPartitionRender
     *  
     * Changes:
     *  Only by entity destruction on SystemDestroy
    */
    public static NativeHashMap<int, SpatialRender> m_spatialPartitionRenderStatics;

    EntityQuery m_locationsEntityQuery;
    EntityQuery m_renderEntityQuery;
    EntityQuery m_renderGroundEntityQuery;
    List<RenderDataIndex> m_renderDataIndices;

    float m_cameraTop, m_cameraBottom, m_cameraLeft, m_cameraRight;
    float m_cameraDamageTop, m_cameraDamageBottom, m_cameraDamageLeft, m_cameraDamageRight;
    Transform m_camera;

    protected override void OnCreate()
    {
        instance = this;
        m_spatialPartitionSeparate = new NativeMultiHashMap<int, SpatialSeparate>(0, Allocator.Persistent);
        m_renderDataIndices = new List<RenderDataIndex>();

        m_locationsEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadWrite<SeparationRadius>()
        );

        m_renderEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadWrite<RenderFrameData>()
        );

        m_renderGroundEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadWrite<RenderFrameData>()
        );
    }

    void InitCameraData()
    {
        Camera camera = Camera.main;
        m_camera = camera.transform;
        m_cameraTop = camera.orthographicSize + 0.5f;
        m_cameraBottom = -camera.orthographicSize - 2;
        m_cameraLeft = -camera.orthographicSize * camera.aspect - 0.5f;
        m_cameraRight = camera.orthographicSize * camera.aspect + 0.5f;

        m_cameraDamageTop = camera.orthographicSize + 5f;
        m_cameraDamageBottom = -camera.orthographicSize - 5;
        m_cameraDamageLeft = -camera.orthographicSize * camera.aspect - 4f;
        m_cameraDamageRight = camera.orthographicSize * camera.aspect + 4f;
    }

    protected override void OnStartRunning()
    {
        InitCameraData();

        if (!m_spatialPartitionDamage.IsCreated)
        {
            m_spatialPartitionDamage = new NativeMultiHashMap<int, SpatialDamage>((int)((m_cameraDamageRight - m_cameraDamageLeft) * (m_cameraDamageTop - m_cameraDamageBottom)) * 50, Allocator.Persistent);
            m_spatialPartitionRender = new NativeMultiHashMap<int, SpatialRender>((int)((m_cameraRight - m_cameraLeft) * (m_cameraTop - m_cameraBottom)) * 50, Allocator.Persistent);
        }
    }

    [BurstCompile]
    //[RequireComponentTag(typeof(TagCollidable), typeof(TagDynamicRender))]
    //struct SetSpatialDamageData: IJobForEachWithEntity<Translation, RectCollider, Life, DestructionData, ContactDamage>
    struct SetSpatialDamageData : IJobForEachWithEntity<Translation, RectCollider, Life, DestructionData, Damage>
    {
        public NativeMultiHashMap<int, SpatialDamage>.ParallelWriter spacialDamage;
        //public NativeMultiHashMap<int, ContactDamageData>.ParallelWriter contactDamages;
        public NativeList<ContactDamageData>.ParallelWriter contactDamages;
        public float spaceChunkLength;
        public int spatialPartitionMultiplierY;
        public float4 limitsRect;
        public int2 playerChunk;

        public void Execute(Entity entity, int index, [ReadOnly]ref Translation location,
            [ReadOnly]ref RectCollider rectCollider, [ReadOnly]ref Life life, 
            [ReadOnly]ref DestructionData destructionData, [ReadOnly]ref Damage damage)
        {
            if (limitsRect.x < location.Value.x && location.Value.x < limitsRect.z &&
                limitsRect.y < location.Value.y && location.Value.y < limitsRect.w)
            {
                int x = (int)(location.Value.x / spaceChunkLength);
                int y = (int)(location.Value.y / spaceChunkLength);
                spacialDamage.Add(x + y * spatialPartitionMultiplierY,
                   new SpatialDamage
                   {
                       entity = entity,
                       location = location.Value,
                       rectCollider = rectCollider.Value,
                       life = life.Value,
                       team = destructionData.Value.x,
                       destructionType = destructionData.Value.y,
                       isEnemy = destructionData.Value.w
                   });
                
                if (destructionData.Value.w == 1 && destructionData.Value.x != 1 && 
                    math.abs(x - playerChunk.x) < 2 && math.abs(y - playerChunk.y) < 2)
                {
                    contactDamages.AddNoResize(new ContactDamageData
                    {
                        location = location.Value,
                        collider = rectCollider.Value,
                        damage = damage.Value
                    });
                    /*
                    contactDamages.Add(0, new ContactDamageData
                    {
                        location = location.Value,
                        collider = rectCollider.Value,
                        damage = damage.Value
                    });*/
                }
                
            }
        }
    }

    struct SetSpatialDamageDataStatic : IJob
    {
        public int4 limitsRect;
        public NativeMultiHashMap<int, SpatialDamage>.ParallelWriter spacialDamage;
        public NativeHashMap<int, SpatialDamage> spacialDamageStatic;
        public int spatialPartitionMultiplierY;
        public float spaceChunkLength;

        public void Execute()
        {
            for (int i = limitsRect.x; i < limitsRect.z; i++)
            {
                for (int j = limitsRect.y; j < limitsRect.w; j++)
                {
                    int key = i + j * spatialPartitionMultiplierY;
                    if (spacialDamageStatic.ContainsKey(key))
                    {
                        float3 position = spacialDamageStatic[key].location;
                        spacialDamage.Add((int)(position.x / spaceChunkLength) + (int)(position.y / spaceChunkLength) * spatialPartitionMultiplierY, spacialDamageStatic[key]);
                    }
                }
            }
        }
    }

    [BurstCompile]
    //[RequireComponentTag(typeof(TagDynamicRender))]
    struct SetRenderPartitionAnimated : IJobForEach<Translation, RenderFrameData>
    {
        public NativeMultiHashMap<int, SpatialRender>.ParallelWriter spatialPartitionRender;
        public float spaceChunkRenderLength;
        public int renderDataIndex;
        public float4 limitsRect;

        public void Execute([ReadOnly]ref Translation location, ref RenderFrameData renderFrameData)
        {
            if (limitsRect.x < location.Value.x && location.Value.x < limitsRect.z &&
                limitsRect.y < location.Value.y && location.Value.y < limitsRect.w)
            {
                //Partition
                //spatialPartitionRender.Add((int)(location.Value.z * spaceChunkRenderLength),
                spatialPartitionRender.Add((int)(renderFrameData.renderZ * spaceChunkRenderLength),
                    new SpatialRender
                    {
                        location = location.Value,
                        renderZ = renderFrameData.renderZ,
                        renderDataIndex = renderDataIndex,
                        matrix = renderFrameData.matrix,
                        frame = renderFrameData.frame
                    });
            }
        }
    }

    struct SetRenderPartitionStatic : IJob {
        public int4 limitsRect;
        public NativeMultiHashMap<int, SpatialRender>.ParallelWriter spatialPartitionRender;
        [ReadOnly] public NativeHashMap<int, SpatialRender> spatialPartitionRenderStatics;
        public int spatialPartitionMultiplierY;
        public float spaceChunkRenderLength;

        public void Execute()
        {
            for (int i = limitsRect.x; i < limitsRect.z; i++)
            {
                for (int j = limitsRect.y; j < limitsRect.w; j++)
                {
                    int key = i + j * spatialPartitionMultiplierY;
                    if (spatialPartitionRenderStatics.ContainsKey(key))
                    {
                        spatialPartitionRender.Add((int)(spatialPartitionRenderStatics[key].renderZ * spaceChunkRenderLength), spatialPartitionRenderStatics[key]);
                    }
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        //****************** Clear spatial partitions buffers
        /*m_spatialPartitionSeparate.Clear();
        int elementsCount = m_locationsEntityQuery.CalculateEntityCount();
        if (elementsCount > m_spatialPartitionSeparate.Capacity)
        {
            m_spatialPartitionSeparate.Capacity = elementsCount;
        }*/
        m_spatialPartitionDamage.Clear();
        m_spatialPartitionRender.Clear();

        //****************** Set spatial partition params
        float spaceChunkLength = GameGlobals.instance.m_spaceChunkLength;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;

        float4 limitsRectFloat;
        int4 limitsRectInt;
        var JHsetSpatialDamage = inputDeps;
        if (PlayerLifeController.instance.Value > 0)
        {
            //****************** Set spatial partition for damage
            limitsRectFloat = new float4((m_camera.position.x + m_cameraDamageLeft), m_camera.position.y + m_cameraDamageBottom,
                m_camera.position.x + m_cameraDamageRight, m_camera.position.y + m_cameraDamageTop);
            float3 playerPos = GameGlobals.PlayerPosition;
            JSystemPlayerDamage.contactDamages.Clear();
            var job2 = new SetSpatialDamageData()
            {
                spacialDamage = m_spatialPartitionDamage.AsParallelWriter(),
                contactDamages = JSystemPlayerDamage.contactDamages.AsParallelWriter(),
                spaceChunkLength = spaceChunkLength,
                spatialPartitionMultiplierY = spatialPartitionMultiplierY,
                limitsRect = limitsRectFloat,
                playerChunk = new int2((int)(playerPos.x / spaceChunkLength), (int)(playerPos.y / spaceChunkLength))
            };
            JHsetSpatialDamage = job2.Schedule(this, JHsetSpatialDamage);

            limitsRectInt = new int4((int)(limitsRectFloat.x),
                (int)(limitsRectFloat.y), (int)(limitsRectFloat.z), (int)(limitsRectFloat.w));
            var job3 = new SetSpatialDamageDataStatic
            {
                spacialDamage = m_spatialPartitionDamage.AsParallelWriter(),
                spacialDamageStatic = m_spacialPartitionDamageStatic,
                spatialPartitionMultiplierY = spatialPartitionMultiplierY,
                spaceChunkLength = spaceChunkLength,
                limitsRect = limitsRectInt,
            };
            JHsetSpatialDamage = job3.Schedule(JHsetSpatialDamage);
        }

        //****************** Set spatial partition for render
        m_renderDataIndices.Clear();
        EntityManager.GetAllUniqueSharedComponentData(m_renderDataIndices);
        limitsRectFloat = RenderCameraLimits;

        JobHandle JHsetRenderPartition = inputDeps;
        for (int i = 0; i < m_renderDataIndices.Count; i++)
        {
            RenderDataIndex renderDataIndex = m_renderDataIndices[i];
            m_renderEntityQuery.AddSharedComponentFilter(renderDataIndex);
            var job4 = new SetRenderPartitionAnimated()
            {
                //Partition
                spatialPartitionRender = m_spatialPartitionRender.AsParallelWriter(),
                spaceChunkRenderLength = GameGlobals.instance.m_spaceChunkRenderLength,
                renderDataIndex = renderDataIndex.Value,
                limitsRect = limitsRectFloat
            };
            JHsetRenderPartition = job4.Schedule(m_renderEntityQuery, JHsetRenderPartition);
            m_renderEntityQuery.ResetFilter();
        }

        limitsRectInt = new int4((int)(limitsRectFloat.x) - 1,
           (int)(limitsRectFloat.y)-5, (int)(math.ceil(limitsRectFloat.z)) + 1, (int)(limitsRectFloat.w));
        var job5 = new SetRenderPartitionStatic
        {
            spatialPartitionRender = m_spatialPartitionRender.AsParallelWriter(),
            spatialPartitionRenderStatics = m_spatialPartitionRenderStatics,
            spatialPartitionMultiplierY = spatialPartitionMultiplierY,
            spaceChunkRenderLength = GameGlobals.instance.m_spaceChunkRenderLength,
            limitsRect = limitsRectInt
        };
        JHsetRenderPartition = job5.Schedule(JHsetRenderPartition);

        var jh = JobHandle.CombineDependencies(JHsetSpatialDamage, JHsetRenderPartition);
        jh.Complete();
        return jh;
    }

    public Vector4 RenderCameraLimits {
        get {
            Vector3 position = GameGlobals.MainCameraTransform.position;
            return new float4(position.x + m_cameraLeft, position.y + m_cameraBottom,
                position.x + m_cameraRight, position.y + m_cameraTop);
        }
    }

    public float4 DamageRectLimits
    {
        get {
            Vector3 position = GameGlobals.MainCameraTransform.position;
            return new float4((position.x + m_cameraDamageLeft), position.y + m_cameraDamageBottom,
                position.x + m_cameraDamageRight, position.y + m_cameraDamageTop);
        }
    }

    public static void Clear()
    {
        if (m_spatialPartitionSeparate.IsCreated)
        {
            m_spatialPartitionSeparate.Dispose();
        }
        if (m_spatialPartitionDamage.IsCreated)
        {
            m_spatialPartitionDamage.Dispose();
        }
        if (m_spatialPartitionRender.IsCreated)
        {
            m_spatialPartitionRender.Dispose();
        }
        if (m_spacialPartitionDamageStatic.IsCreated)
        {
            m_spacialPartitionDamageStatic.Dispose();
        }
        if (m_spatialPartitionRenderStatics.IsCreated)
        {
            m_spatialPartitionRenderStatics.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
