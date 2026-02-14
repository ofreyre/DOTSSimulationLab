using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public struct DestroyData
{
    public Entity entity;
    public float3 location;
    public float3 projectileLocation;
    public int explosion;
    public int destructionType;
    public int team;
    public int isEnemy;
}

//[DisableAutoCreation]
[UpdateAfter(typeof(JSystemDeathTime))]
[UpdateAfter(typeof(JSystemDamage))]
[UpdateAfter(typeof(SystemUserInput))]
public class SystemDestroy : ComponentSystem
{
    public static SystemDestroy instance;
    public NativeMultiHashMap<int, DestroyData> m_toDestroy;

    public const int TODESTROY = 0;
    public const int TODESTROY_COLLECTABLE = 1;
    public const int TODESTROY_ENDTIME = 2;
    float4 m_explosionCameraRect;
    Transform m_camera;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        m_toDestroy = new NativeMultiHashMap<int, DestroyData>(3000, Allocator.Persistent);
    }

    protected override void OnStartRunning()
    {
        base.OnStartRunning();

        m_camera = GameGlobals.MainCamera.transform;
        m_explosionCameraRect = new float4(-GameGlobals.MainCamera.orthographicSize * GameGlobals.MainCamera.aspect - 1,
            -GameGlobals.MainCamera.orthographicSize - 1,
            GameGlobals.MainCamera.orthographicSize * GameGlobals.MainCamera.aspect + 1,
            GameGlobals.MainCamera.orthographicSize + 1);
    }

    protected override void OnUpdate()
    {
        var toDestroy = m_toDestroy.GetValuesForKey(TODESTROY);
        int deadEnemies = 0;
        float time = (float)Time.ElapsedTime;
        foreach (DestroyData dd in toDestroy)
        {
            if (dd.destructionType == -1)
            {
                EntityManager.DestroyEntity(dd.entity);
                int key = (int)(dd.location.x) + (int)(dd.location.y) * GameGlobals.instance.m_spatialPartitionMultiplierY;
                JSystemSpatialPartition.m_spacialPartitionDamageStatic.Remove(key);
                JSystemSpatialPartition.m_spatialPartitionRenderStatics.Remove(key);
                JSystemSeparate.m_spatialPartitionSeparateStatic.Remove(key);
            }
            else if (EntityManager.Exists(dd.entity))
            {
                if (dd.destructionType == 0)
                {
                    if (dd.isEnemy == 1)
                    {
                        deadEnemies += 1;
                        EntityManager.DestroyEntity(EntityManager.GetComponentData<ShadowChild>(dd.entity).Value);
                    }
                    EntityManager.DestroyEntity(dd.entity);
                }
                else if (dd.destructionType == 1)
                {
                    //EntityManager.RemoveComponent<TagCollidable>(dd.entity);
                    EntityManager.RemoveComponent<TagAutoseek>(dd.entity);
                    EntityManager.RemoveComponent<AccumulatedVelocity>(dd.entity);
                    EntityManager.RemoveComponent<VehicleLimits>(dd.entity);
                    EntityManager.RemoveComponent<VehicleVelocity>(dd.entity);
                    EntityManager.RemoveComponent<RectCollider>(dd.entity);
                    EntityManager.RemoveComponent<SeparationRadius>(dd.entity);

                    EntityManager.SetComponentData(dd.entity, new Life { Value = -1 });
                    int NPCindex = EntityManager.GetComponentData<NPCstate>(dd.entity).NPCindex;
                    StateAnimationData animationData = JSystemNPC.m_npcStateAnimationData[NPCindex * GameGlobals.NPCstates + 3];
                    EntityManager.SetComponentData(dd.entity, new NPCstate
                    {
                        NPCindex = NPCindex,
                        Value = 3, //death
                        endTime = time + animationData.duration
                    });
                    EntityManager.SetComponentData(dd.entity, new AnimationData {
                        animationIndex = animationData.animationIndex,
                        framesCount = animationData.framesCount
                    });

                    EntityManager.SetComponentData(dd.entity, new TimeControl
                    {
                        timeEnd = time-1,
                        index = -1
                    });
                }
                else //dd.destructionType == 2, player
                {
                    PlayerLifeController.instance.Value = 0;
                }

                if (dd.explosion > -1)
                {
                    float3 camera = m_camera.position;
                    if (dd.location.x > camera.x + m_explosionCameraRect.x && dd.location.x < camera.x + m_explosionCameraRect.z &&
                    dd.location.y > camera.y + m_explosionCameraRect.y && dd.location.y < camera.y + m_explosionCameraRect.w)
                    {
                        FactoryEntities.instance.SpawnExplosion(dd.explosion, dd.location);
                    }
                    else
                    {
                        AudioManager.instance.Play(CreationalTemplates.m_explosions[dd.explosion].aundioIndex);
                    }
                }
            }
        }
        if (deadEnemies > 0)
        {
            EnemiesCountController.instance.EnemiesCount -= deadEnemies;
        }
        toDestroy.Dispose();

        toDestroy = m_toDestroy.GetValuesForKey(TODESTROY_ENDTIME);
        foreach (DestroyData dd in toDestroy)
        {
            if (EntityManager.Exists(dd.entity))
            {
                EntityManager.DestroyEntity(dd.entity);
                float3 camera = m_camera.position;
                if (dd.explosion > -1 && dd.location.x > camera.x + m_explosionCameraRect.x && dd.location.x < camera.x + m_explosionCameraRect.z &&
                    dd.location.x > camera.y + m_explosionCameraRect.y && dd.location.y < camera.y + m_explosionCameraRect.w)
                {
                    FactoryEntities.instance.SpawnExplosion(dd.explosion, dd.location);
                }
            }
        }
        toDestroy.Dispose();

        toDestroy = m_toDestroy.GetValuesForKey(TODESTROY_COLLECTABLE);
        int collected= 0;
        foreach (DestroyData dd in toDestroy)
        {
            if (EntityManager.Exists(dd.entity))
            {
                Collectable collectable = EntityManager.GetComponentData<Collectable>(dd.entity);
                int type = (int)collectable.type;
                switch (collectable.type)
                {
                    case COLLECTABLE_TYPE.projectile00:
                    case COLLECTABLE_TYPE.projectile01:
                    case COLLECTABLE_TYPE.projectile02:
                    case COLLECTABLE_TYPE.projectile03:
                    case COLLECTABLE_TYPE.projectile04:
                    case COLLECTABLE_TYPE.projectile05:
                        EventManager.DispatchOnProjectileCollected(collectable.index, collectable.amount);
                        EntityManager.DestroyEntity(dd.entity);
                        collected++;
                        break;
                    case COLLECTABLE_TYPE.life:
                        if (!PlayerLifeController.instance.FullLife)
                        {
                            EventManager.DispatchOnLifeCollected(collectable.index, collectable.amount);
                            EntityManager.DestroyEntity(dd.entity);
                            collected++;
                        }
                        break;
                    case COLLECTABLE_TYPE.lifeMax:
                        //PlayerLifeController.instance.Value += collectable.amount;
                        EventManager.DispatchOnLifeMaxCollected(collectable.index, collectable.amount);
                        EntityManager.DestroyEntity(dd.entity);
                        collected++;
                        break;
                    case COLLECTABLE_TYPE.speed:
                        EventManager.DispatchOnSpeedCollected(collectable.index, collectable.amount);
                        EntityManager.DestroyEntity(dd.entity);
                        break;
                    case COLLECTABLE_TYPE.invensibility:
                        EntityManager.DestroyEntity(dd.entity);
                        break;
                    default:
                        break;
                }
            }
        }
        toDestroy.Dispose();
        if (collected > 0)
        {
            JSpatialPartitionCollectables.instance.Enabled = true;
        }

        m_toDestroy.Clear();
    }

    public static void Clear()
    {
        if (instance.m_toDestroy.IsCreated)
        {
            instance.m_toDestroy.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
