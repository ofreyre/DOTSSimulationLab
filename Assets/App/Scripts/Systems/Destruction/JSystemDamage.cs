using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

//[DisableAutoCreation]
//[UpdateBefore(typeof(JSystemPrerender))]
[UpdateAfter(typeof(JSystemSpatialPartition))]
public class JSystemDamage : JobComponentSystem
{
    struct Damaged {
        public Entity entity;
        public float life;
        public float3 projectileLocation;
        public float3 location;
        public int team;
        public int destructionType;
        public int explosion;
        public int isEnemy;
    }

    public static JSystemDamage instance;
    NativeMultiHashMap<int, Damaged> m_damaged;
    public NativeList<Entity> m_dead;
    EntityManager m_entityManager;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        m_damaged = new NativeMultiHashMap<int, Damaged>(1500, Allocator.Persistent);
        m_dead = new NativeList<Entity>(Allocator.Persistent);
        //m_entityManager = World.Active.EntityManager;
        m_entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
    }

    [BurstCompile]
    struct SetDamage : IJobForEachWithEntity<Damage, Translation, Life, DestructionData, CircleCollider>
    {
        [ReadOnly] public NativeMultiHashMap<int, SpatialDamage> spacialDamage;
        [WriteOnly] public NativeMultiHashMap<int, Damaged>.ParallelWriter damaged;
        [WriteOnly] public NativeMultiHashMap<int, DestroyData>.ParallelWriter collidedProjectiles;
        public float spaceChunkLength;
        public int spatialPartitionMultiplierY;
        public int TODESTROY;

        public void Execute(Entity entity, int index, [ReadOnly]ref Damage damage, 
            [ReadOnly]ref Translation location, ref Life life, [ReadOnly]ref DestructionData destructionData
            , [ReadOnly]ref CircleCollider circleCollider)
        {
            SpatialDamage spatialDamageData;
            NativeMultiHashMapIterator<int> quadrantsIterator;
            float radius = circleCollider.Value;
            float inflictedDamage = 0;
            int j1 = (int)(location.Value.y / spaceChunkLength) + 1;
            for (int j = j1 - 4; j < j1; j++)
            {
                int quadrantKey = (int)(location.Value.x / spaceChunkLength) + j * spatialPartitionMultiplierY;
                if (spacialDamage.TryGetFirstValue(quadrantKey, out spatialDamageData, out quadrantsIterator))
                {
                    do
                    {
                        if (destructionData.Value.x != spatialDamageData.team)
                        {
                            float boidlife = spatialDamageData.life;
                            float4 boidCollider = spatialDamageData.rectCollider;
                            float3 boidLocation = spatialDamageData.location;
                            bool collide = false;
                            /*if (radius == 0f)
                            {
                                collide = boidLocation.x + boidCollider.x < location.Value.x && location.Value.x < boidLocation.x + boidCollider.z &&
                                        boidLocation.y + boidCollider.y < location.Value.y && location.Value.y < boidLocation.y + boidCollider.w;

                                //collide = boidLocation.x - 30 < location.Value.x && location.Value.x < boidLocation.x + 5 &&
                                //        boidLocation.y - 5 < location.Value.y && location.Value.y < boidLocation.y + 200;
                            }
                            /*else*/
                            {
                                float dx = math.clamp(location.Value.x, boidLocation.x + boidCollider.x, boidLocation.x + boidCollider.z) - location.Value.x;
                                float dy = math.clamp(location.Value.y, boidLocation.y + boidCollider.y, boidLocation.y + boidCollider.w) - location.Value.y;
                                collide = (dx * dx + dy * dy) < (radius * radius);
                            }

                            if (collide)
                            {
                                inflictedDamage = damage.Value;
                                damaged.Add(0, new Damaged()
                                {
                                    entity = spatialDamageData.entity,
                                    life = spatialDamageData.life - inflictedDamage,
                                    projectileLocation = location.Value,
                                    location = spatialDamageData.location,
                                    team = spatialDamageData.team,
                                    destructionType = spatialDamageData.destructionType,
                                    explosion = destructionData.Value.z,
                                    isEnemy = spatialDamageData.isEnemy
                                });
                                life.Value -= spatialDamageData.life;
                                if (life.Value <= 0)
                                {
                                    collidedProjectiles.Add(TODESTROY, new DestroyData()
                                    {
                                        entity = entity,
                                        location = location.Value,
                                        projectileLocation = location.Value,
                                        team = destructionData.Value.x,
                                        destructionType = destructionData.Value.y,
                                        explosion = destructionData.Value.z
                                    });
                                }
                            }
                        }
                    } //while ((radius != 0 || inflictedDamage == 0) && quadrants.TryGetNextValue(out spatialPartitionData, ref quadrantsIterator));
                    while (spacialDamage.TryGetNextValue(out spatialDamageData, ref quadrantsIterator));
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        m_damaged.Clear();

        //DebugDamage();
        //return inputDeps;

        JobHandle jh = inputDeps;
        SetDamage setDamage = new SetDamage()
        {
            spacialDamage = JSystemSpatialPartition.m_spatialPartitionDamage,
            damaged = m_damaged.AsParallelWriter(),
            spaceChunkLength = GameGlobals.instance.m_spaceChunkLength,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            collidedProjectiles = SystemDestroy.instance.m_toDestroy.AsParallelWriter(),
            TODESTROY = SystemDestroy.TODESTROY,
        };
        jh = setDamage.Schedule(this, inputDeps);
        jh.Complete();

        NativeArray<Damaged> damagedArray = m_damaged.GetValueArray(Allocator.Temp);
        if (damagedArray.Length > 0)
        {
            for (int i = 0; i < damagedArray.Length; i++)
            {
                Damaged damaged = damagedArray[i];
                if (EntityManager.Exists(damaged.entity) || damaged.destructionType == -1)
                {   
                    if (damaged.life > 0)
                    {
                        if (damaged.destructionType == -1)
                        {
                            int key = (int)(damaged.location.x) + (int)(damaged.location.y) * GameGlobals.instance.m_spatialPartitionMultiplierY;
                            SpatialDamage spatialDamage = JSystemSpatialPartition.m_spacialPartitionDamageStatic[key];
                            spatialDamage.life = damaged.life;
                            JSystemSpatialPartition.m_spacialPartitionDamageStatic[key] = spatialDamage;
                        }
                        else
                        {
                            EntityManager.SetComponentData(damaged.entity, new Life() { Value = damaged.life });
                        }
                    }
                    else
                    {
                        int key = (int)(damaged.location.x) + (int)(damaged.location.y) * GameGlobals.instance.m_spatialPartitionMultiplierY;
                        SystemDestroy.instance.m_toDestroy.Add(SystemDestroy.TODESTROY,
                            new DestroyData()
                            {
                                entity = damaged.entity,
                                location = damaged.location,
                                projectileLocation = damaged.projectileLocation,
                                explosion = damaged.explosion,
                                destructionType = damaged.destructionType,
                                team = damaged.team,
                                isEnemy = damaged.isEnemy
                            });
                    }
                }
            }
            PlayerLifeController.instance.UpdateLife();
        }
        damagedArray.Dispose();
        return jh;
    }

    void DebugDamage()
    {
        var spacialDamage = JSystemSpatialPartition.m_spatialPartitionDamage;
        var spaceChunkLength = GameGlobals.instance.m_spaceChunkLength;
        var damaged = m_damaged;
        var spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        var collidedProjectiles = SystemDestroy.instance.m_toDestroy.AsParallelWriter();
        var TODESTROY = SystemDestroy.TODESTROY;

        Entities.ForEach((Entity entity, ref Damage damage,
        ref Translation location, ref Life life, ref DestructionData destructionData,
        ref CircleCollider circleCollider) => 
        {
            SpatialDamage spatialDamageData;
            NativeMultiHashMapIterator<int> quadrantsIterator;
            float radius = circleCollider.Value;
            float inflictedDamage = 0;
            int quadrantKey = (int)(location.Value.x / spaceChunkLength) + (int)(location.Value.y / spaceChunkLength) * spatialPartitionMultiplierY;
            if (spacialDamage.TryGetFirstValue(quadrantKey, out spatialDamageData, out quadrantsIterator))
            {
                do
                {
                    if (destructionData.Value.x != spatialDamageData.team)
                    {
                        float boidlife = spatialDamageData.life;
                        float4 boidCollider = spatialDamageData.rectCollider;
                        float3 boidLocation = spatialDamageData.location;
                        bool collide = false;
                        //if (radius == 0f)
                        {
                            collide = boidLocation.x + boidCollider.x < location.Value.x && location.Value.x < boidLocation.x + boidCollider.z &&
                                    boidLocation.y + boidCollider.y < location.Value.y && location.Value.y < boidLocation.y + boidCollider.w;

                            //Debug.Log((new Vector3(boidLocation.x, boidLocation.y, boidLocation.z)) + "    " + new Vector4(boidLocation.x + boidCollider.x,
                            //    boidLocation.y + boidCollider.y, boidLocation.x + boidCollider.z, boidLocation.y + boidCollider.w));

                            //collide = boidLocation.x - 30 < location.Value.x && location.Value.x < boidLocation.x + 5 &&
                            //        boidLocation.y - 5 < location.Value.y && location.Value.y < boidLocation.y + 200;
                        }
                        /*else
                        {
                            float dx = math.clamp(location.Value.x, boidLocation.x + boidCollider.x, boidLocation.x + boidCollider.z) - location.Value.x;
                            float dy = math.clamp(location.Value.y, boidLocation.y + boidCollider.y, boidLocation.y + boidCollider.w) - location.Value.y;
                            collide = (dx * dx + dy * dy) < (radius * radius);
                        }*/

                        if (collide)
                        {
                            inflictedDamage = damage.Value;
                            damaged.Add(0, new Damaged()
                            {
                                entity = spatialDamageData.entity,
                                life = spatialDamageData.life - inflictedDamage,
                                projectileLocation = location.Value,
                                location = spatialDamageData.location,
                                team = spatialDamageData.team,
                                destructionType = spatialDamageData.destructionType,
                                explosion = destructionData.Value.z,
                                isEnemy = spatialDamageData.isEnemy
                            });
                            life.Value -= spatialDamageData.life;
                            if (life.Value <= 0)
                            {
                                collidedProjectiles.Add(TODESTROY, new DestroyData()
                                {
                                    entity = entity,
                                    location = location.Value,
                                    projectileLocation = location.Value,
                                    team = destructionData.Value.x,
                                    destructionType = destructionData.Value.y,
                                    explosion = destructionData.Value.z
                                });
                            }
                        }
                    }
                } //while ((radius != 0 || inflictedDamage == 0) && quadrants.TryGetNextValue(out spatialPartitionData, ref quadrantsIterator));
                while (spacialDamage.TryGetNextValue(out spatialDamageData, ref quadrantsIterator));
            }
        }).Run();
    }

    public static void Clear()
    {
        if (instance.m_damaged.IsCreated)
        {
            instance.m_damaged.Dispose();
        }
        if (instance.m_dead.IsCreated)
        {
            instance.m_dead.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
