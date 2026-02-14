using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public struct StateAnimationData
{
    public int animationIndex;
    public int framesCount;
    public float frameDuration;
    public float duration;
}

public struct NPCprojectileData
{
    public int projectileIndex;
    public float shotDistance2;
    public float probability;
    public bool isSeeker;
}

//[DisableAutoCreation]
[UpdateBefore(typeof(JSystemSpriteSheetAnimation))]
//[UpdateBefore(typeof(JSystemSpatialPartition))]
public class JSystemNPC : JobComponentSystem
{

    // 0 = idle     ->  walk
    // 1 = walk     ->  attack
    // 2 = attack   ->  idle
    // 3 = die

    public static JSystemNPC instance;
    public static NativeArray<StateAnimationData> m_npcStateAnimationData;
    public static NativeMultiHashMap<int, NPCprojectileData> m_npcProjectiles;
    public static NativeArray<float> m_npcShootOffsetY;

    //NativeArray<int> m_destroyed;

    public struct ShotData {
        public float3 position;
        public int projectileIndex;
        public int team;
        public int NPCindex;
    }

    NativeMultiHashMap<int, ShotData> m_shotLocations;
    NativeMultiHashMap<int, Entity> m_attackEntities;
    NativeMultiHashMap<int, Entity> m_walkEntities;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        m_shotLocations = new NativeMultiHashMap<int, ShotData>(500, Allocator.Persistent);
        m_attackEntities = new NativeMultiHashMap<int, Entity>(500, Allocator.Persistent);
        m_walkEntities = new NativeMultiHashMap<int, Entity>(500, Allocator.Persistent);
        //m_destroyed = new NativeArray<int>(1, Allocator.Persistent);
    }

    [BurstCompile]
    struct NPCfsm : IJobForEachWithEntity<NPCstate, Life, AnimationData, Translation, ProjectileData, DestructionData>
    {
        [ReadOnly] public NativeArray<StateAnimationData> npcStateAnimationData;
        [ReadOnly] public NativeMultiHashMap<int, NPCprojectileData> npcProjectiles;
        [WriteOnly] public NativeMultiHashMap<int, DestroyData>.ParallelWriter toDestroy;
        [WriteOnly] public NativeMultiHashMap<int, ShotData>.ParallelWriter shotLocations;
        [WriteOnly] public NativeMultiHashMap<int, Entity>.ParallelWriter attackEntities;
        [WriteOnly] public NativeMultiHashMap<int, Entity>.ParallelWriter walkEntities;
        public float time;
        public int TODESTROY;
        public float3 target;
        public int NPCstates;
        public float prob;

        //public NativeArray<int> destroyed;

        public void Execute(Entity entity, int index, ref NPCstate nPCstate, [ReadOnly]ref Life life, 
            ref AnimationData animation, [ReadOnly]ref Translation translation, 
            ref ProjectileData projectileData, [ReadOnly]ref DestructionData destructionData)
        {
            if (nPCstate.Value == 3) //die
            {
                if (time > nPCstate.endTime)
                {
                    toDestroy.Add(TODESTROY, new DestroyData
                    {
                        entity = entity,
                        isEnemy = destructionData.Value.w
                    });
                }
            }
            else
            {
                int nPCstateValue = nPCstate.Value;

                switch (nPCstate.Value)
                {
                    case 0: //idle
                        if (time > nPCstate.endTime)
                        {
                            if (nPCstate.stopOnIdle)
                            {
                                walkEntities.Add(0, entity);
                            }
                            nPCstate.Value = 1;

                            NPCprojectileData npcProjectile;
                            NativeMultiHashMapIterator<int> projectilesIterator;

                            int projectileIndex = 0;
                            if (npcProjectiles.TryGetFirstValue(nPCstate.NPCindex, out npcProjectile, out projectilesIterator))
                            {
                                do
                                {
                                    if (prob < npcProjectile.probability)
                                    {
                                        break;
                                    }
                                    projectileIndex++;
                                }
                                while (npcProjectiles.TryGetNextValue(out npcProjectile, ref projectilesIterator));
                            }
                            projectileData.projectileIndex = projectileIndex;
                            projectileData.shotDistance2 = npcProjectile.shotDistance2;
                        }
                        break;
                    case 1: //walk
                        if (math.distancesq(target, translation.Value) < projectileData.shotDistance2)
                        {
                            nPCstate.Value = 2;
                            if (nPCstate.stopOnIdle)
                            {
                                attackEntities.Add(0, entity);
                            }
                        }
                        break;
                    case 2: //attack
                        if (time > nPCstate.endTime)
                        {
                            shotLocations.Add(0, new ShotData
                            {
                                position = translation.Value,
                                projectileIndex = projectileData.projectileIndex,
                                team = destructionData.Value.x,
                                NPCindex = nPCstate.NPCindex
                            });
                            nPCstate.Value = 0;
                        }
                        break;
                    default:
                        break;
                }

                if (nPCstateValue != nPCstate.Value)
                {
                    //destroyed[0] = nPCstate.NPCindex * 5 + nPCstate.Value;
                    StateAnimationData animationData = npcStateAnimationData[nPCstate.NPCindex * NPCstates + nPCstate.Value];
                    animation.animationIndex = animationData.animationIndex;
                    animation.framesCount = animationData.framesCount;
                    animation.frameDuration = animationData.frameDuration;
                    nPCstate.endTime = time + animationData.duration;
                }
            }

        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        m_shotLocations.Clear();
        //m_destroyed[0] = -1;

        float3 playerPos = GameGlobals.PlayerPosition;
        var job = new NPCfsm
        {
            npcStateAnimationData = m_npcStateAnimationData,
            npcProjectiles = m_npcProjectiles,
            toDestroy = SystemDestroy.instance.m_toDestroy.AsParallelWriter(),
            shotLocations = m_shotLocations.AsParallelWriter(),
            attackEntities = m_attackEntities.AsParallelWriter(),
            walkEntities = m_walkEntities.AsParallelWriter(),
            TODESTROY = SystemDestroy.TODESTROY,
            //time = Time.time,
            time = (float)Time.ElapsedTime,
            target = playerPos,
            NPCstates = GameGlobals.NPCstates,
            prob = GameGlobals.Random.NextFloat()

            //destroyed = m_destroyed
        };
        var jh = job.Schedule(this, inputDeps);
        jh.Complete();

        //if (m_destroyed[0] > -1)
        //{
        //    debug.log("animationdata = " + m_destroyed[0]);
        //}

        playerPos.y += 0.5f;
        NativeArray<ShotData> shotArray = m_shotLocations.GetValueArray(Allocator.Temp);
        if (shotArray.Length > 0)
        {
            for (int i = 0; i < shotArray.Length; i++)
            {
                ShotData shotData = shotArray[i];
                float3 direction = math.normalize(playerPos - shotData.position);


                NPCprojectileData npcProjectile;
                NativeMultiHashMapIterator<int> projectilesIterator;
                int projectileIndex = 0;
                if (m_npcProjectiles.TryGetFirstValue(shotData.NPCindex, out npcProjectile, out projectilesIterator))
                {
                    do
                    {
                        if (projectileIndex == shotData.projectileIndex)
                        {
                            break;
                        }
                        projectileIndex++;
                    }
                    while (m_npcProjectiles.TryGetNextValue(out npcProjectile, ref projectilesIterator));
                }
                if (!npcProjectile.isSeeker)
                {
                    shotData.position.y += m_npcShootOffsetY[shotData.NPCindex];
                    FactoryEntities.instance.SpawnProjectile(shotData.team, npcProjectile.projectileIndex, shotData.position + direction, direction, true);
                }
                else
                {
                    shotData.position.y += m_npcShootOffsetY[shotData.NPCindex];
                    FactoryEntities.instance.SpawnSeekerProjectiles(shotData.team, npcProjectile.projectileIndex, shotData.position, direction);
                }
            }
        }
        shotArray.Dispose();

        NativeArray<Entity> entities = m_attackEntities.GetValueArray(Allocator.TempJob);
        if (entities.Length > 0)
        {
            for (int i = 0; i < entities.Length; i++)
            {
                //EntityManager.RemoveComponent<VehicleVelocity>(entities[i]);
                //EntityManager.RemoveComponent<TagAutoseek>(entities[i]);
            }
            m_attackEntities.Clear();
        }
        entities.Dispose();

        entities = m_walkEntities.GetValueArray(Allocator.TempJob);
        if (entities.Length > 0)
        {
            for (int i = 0; i < entities.Length; i++)
            {
                //EntityManager.AddComponent<VehicleVelocity>(entities[i]);
                //EntityManager.AddComponent<TagAutoseek>(entities[i]);
            }
            m_walkEntities.Clear();
        }
        entities.Dispose();
        return jh;
    }

    public static void Clear()
    {
        if (m_npcStateAnimationData.IsCreated)
        {
            m_npcStateAnimationData.Dispose();
        }
        if (m_npcProjectiles.IsCreated)
        {
            m_npcProjectiles.Dispose();
        }
        if (m_npcShootOffsetY.IsCreated)
        {
            m_npcShootOffsetY.Dispose();
        }
        if (instance.m_shotLocations.IsCreated)
        {
            instance.m_shotLocations.Dispose();
        }
        if (instance.m_attackEntities.IsCreated)
        {
            instance.m_attackEntities.Dispose();
        }
        if (instance.m_walkEntities.IsCreated)
        {
            instance.m_walkEntities.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
