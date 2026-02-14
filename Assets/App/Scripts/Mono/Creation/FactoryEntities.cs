using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Transforms;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Jobs;

public class FactoryEntities : MonoBehaviour, IInstantiable, IInitiable
{
    public static FactoryEntities instance;

    EntityManager m_entityManager;
    public EntityArchetype m_boidArchetype;
    public EntityArchetype m_intelligentBoidArchetype;
    EntityArchetype m_playerArchetype;
    EntityArchetype m_projectileArchetype;
    EntityArchetype m_seekerProjectileArchetype;
    EntityArchetype m_explosionArchetype;
    EntityArchetype m_environmentalCollidableArchetype;
    EntityArchetype m_environmentalNonCollidableArchetype;
    public EntityArchetype m_environmentalCollectableArchetype;
    EntityArchetype m_childArchetype;
    EntityArchetype m_NonAnimatedChildArchetype;
    public EntityArchetype m_shadowArchetype;

    [HideInInspector] public List<RenderDataIndex> m_renderDataIndices;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        //m_entityManager = World.Active.EntityManager;
        m_entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        InitArchetypes();
    }

    void InitArchetypes()
    {
        m_playerArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            //ComponentType.ReadOnly<TagCollidable>(),
            ComponentType.ReadOnly<TagManualSeek>(),
            ComponentType.ReadOnly<ShadowChild>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<VehicleLimits>(),
            ComponentType.ReadWrite<VehicleVelocity>(),
            ComponentType.ReadWrite<SeparationRadius>(),
            ComponentType.ReadWrite<SeparationData>(),
            ComponentType.ReadWrite<AccumulatedVelocity>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadWrite<Life>(),
            ComponentType.ReadWrite<DestructionData>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadWrite<Damage>()
           );

        m_childArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<NonUniformScale>(),
            ComponentType.ReadWrite<LocalTranslation>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadWrite<TimeControl>()
        );

        m_NonAnimatedChildArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<NonUniformScale>(),
            ComponentType.ReadWrite<LocalTranslation>()
        );

        m_boidArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            //ComponentType.ReadOnly<TagCollidable>(),
            ComponentType.ReadOnly<TagAutoseek>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<ShadowChild>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<TemplateIndex>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<VehicleLimits>(),
            ComponentType.ReadWrite<VehicleVelocity>(),
            ComponentType.ReadWrite<SeparationRadius>(),
            ComponentType.ReadWrite<SeparationData>(),
            ComponentType.ReadWrite<AccumulatedVelocity>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadWrite<Life>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<DestructionData>(),
            ComponentType.ReadOnly<Damage>()
        );

        m_intelligentBoidArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<TagAutoseek>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<ShadowChild>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<VehicleLimits>(),
            ComponentType.ReadWrite<VehicleVelocity>(),
            ComponentType.ReadWrite<SeparationRadius>(),
            ComponentType.ReadWrite<SeparationData>(),
            ComponentType.ReadWrite<AccumulatedVelocity>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadWrite<Life>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<NPCstate>(),
            ComponentType.ReadWrite<DestructionData>(),
            ComponentType.ReadOnly<ProjectileData>(),
            ComponentType.ReadOnly<Damage>()
        );

        m_projectileArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            //ComponentType.ReadOnly<TagCollidable>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<VehicleVelocity>(),
            ComponentType.ReadOnly<DeathTime>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadOnly<CircleCollider>(),
            ComponentType.ReadWrite<Damage>(),
            ComponentType.ReadWrite<Life>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<DestructionData>()
        );

        m_seekerProjectileArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<TagLookAtVehicleVelocity>(),
            ComponentType.ReadOnly<TagAutoseek>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<VehicleVelocity>(),
            ComponentType.ReadWrite<VehicleLimits>(),
            ComponentType.ReadWrite<AccumulatedVelocity>(),
            ComponentType.ReadOnly<DeathTime>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadOnly<CircleCollider>(),
            ComponentType.ReadWrite<Damage>(),
            ComponentType.ReadWrite<Life>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<DestructionData>()
        );

        m_explosionArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadOnly<DeathTime>(),
            ComponentType.ReadOnly<RectCollider>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<DestructionData>()
        );

        m_environmentalCollidableArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            //ComponentType.ReadOnly<TagCollidable>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadWrite<Translation>()
            //ComponentType.ReadOnly<RectCollider>(),
            //ComponentType.ReadWrite<DestructionData>()
        );

        m_environmentalNonCollidableArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>()
        );

        m_environmentalCollectableArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            ComponentType.ReadOnly<TagCollectable>(),
            //ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadOnly<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<Collectable>()
        );

        m_shadowArchetype = m_entityManager.CreateArchetype(
            ComponentType.ReadOnly<TagSurvival>(),
            //ComponentType.ReadOnly<TagDynamicRender>(),
            ComponentType.ReadOnly<RenderDataIndex>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadOnly<AnimationData>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<Translation>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadOnly<NonUniformScale>(),
            ComponentType.ReadWrite<LocalPosition>()
        );
    }

    public static T GetComponentData<T>(Entity entity) where T : struct, IComponentData
    {
        return instance.m_entityManager.GetComponentData<T>(entity);
    }

    public Entity SpawnPlayer(float3 position)
    {
        TemplatePlayer template = CreationalTemplates.m_player;

        //Player
        Entity player = m_entityManager.CreateEntity(m_playerArchetype);
        m_entityManager.SetComponentData(player, new Translation { Value = position });
        m_entityManager.SetComponentData(player, template.vehicleLimits);
        m_entityManager.SetComponentData(player, template.separationRadius);
        m_entityManager.SetComponentData(player, template.separationData);
        m_entityManager.SetComponentData(player, template.rectCollider );
        m_entityManager.SetComponentData(player, template.life );
        m_entityManager.SetComponentData(player, template.destructionData );
        m_entityManager.SetComponentData(player, new Damage { Value = 1000000 });
        var PlayerTRS = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(1, 1, 1));
        Entity legs = m_entityManager.CreateEntity(m_childArchetype);
        float3 playerPosition = position;

        m_entityManager.SetSharedComponentData(legs, m_renderDataIndices[template.legsRenderDataIndex - 1]);
        //m_entityManager.SetComponentData(legs, m_renderDataIndices[template.legsRenderDataIndex - 1]);
        m_entityManager.SetComponentData(legs, template.legsAnimation);
        m_entityManager.SetComponentData(legs, template.legsScale);
        m_entityManager.SetComponentData(legs, new LocalTranslation { Value = new float3(0,0,0) });
        m_entityManager.SetComponentData(legs, new Rotation { Value = Quaternion.identity });
        position.z = position.y * GameGlobals.instance.m_positionYmultiplier;
        m_entityManager.SetComponentData(legs, template.legsScale);
        var LegsTRS = Matrix4x4.TRS(position, Quaternion.identity, template.legsScale.Value);
        m_entityManager.SetComponentData(legs, new RenderFrameData
        {
            frame = template.legsInitialAnimationFrame,
            matrix = PlayerTRS * LegsTRS
        });

        //Body
        Entity bodyEntity = m_entityManager.CreateEntity(m_childArchetype);
        m_entityManager.SetSharedComponentData(bodyEntity, m_renderDataIndices[template.bodyRenderDataIndex - 1]);
        //m_entityManager.SetComponentData(bodyEntity, m_renderDataIndices[4]);
        m_entityManager.SetComponentData(bodyEntity, template.bodyAnimation);
        m_entityManager.SetComponentData(bodyEntity, template.bodyScale);
        m_entityManager.SetComponentData(bodyEntity, new Rotation { Value = Quaternion.identity });
        m_entityManager.SetComponentData(bodyEntity, new LocalTranslation { Value = template.bodyLocalPosition });
        m_entityManager.SetComponentData(bodyEntity, new Translation { Value = position + template.bodyLocalPosition });
        m_entityManager.SetComponentData(bodyEntity, template.bodyScale);
        m_entityManager.SetComponentData(bodyEntity, new TimeControl
        {
            timeEnd = Time.time + 0.015f,
            index = 0
        });

        var ChildTRS = Matrix4x4.TRS(template.bodyLocalPosition, Quaternion.identity, template.bodyScale.Value);
        m_entityManager.SetComponentData(bodyEntity, new RenderFrameData
        {
            frame = template.bodyInitialAnimationFrame,
            matrix = PlayerTRS * ChildTRS
        });


        JSystemLocalToWorld.legs = legs;
        JSystemLocalToWorld.body = bodyEntity;

        SpawnShadow(player, playerPosition, template.legsRenderDataIndex - 1, template.shadowAnimationData, template.shadowInitialAnimationFrame, template.shadowScale, template.shadowOffset);

        return player;
    }

    public Entity GetGun(int index = 0)
    {
        TemplateGun template = CreationalTemplates.m_guns[index];
        Entity entity = m_entityManager.CreateEntity(m_NonAnimatedChildArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        SetGunComponents(entity, index);
        return entity;
    }

    public void SetGunComponents(Entity entity, int index)
    {
        TemplateGun template = CreationalTemplates.m_guns[index];

        m_entityManager.SetComponentData(entity, template.scale);
        m_entityManager.SetComponentData(entity, new LocalTranslation { Value = template.localPosition });
        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.sprite
        });
    }

    public Matrix4x4 GetGunLocalMatrix(int index)
    {
        TemplateGun template = CreationalTemplates.m_guns[index];
        return Matrix4x4.TRS(template.localPosition, Quaternion.identity, template.scale.Value);
    }

    public Entity SpawnSimpleNPC(int NPCindex, float3 position)
    {
        TemplateSimpleNPC template = CreationalTemplates.m_simpleNPCs[NPCindex];
        Entity entity;
        entity = m_entityManager.CreateEntity(m_boidArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        m_entityManager.SetComponentData(entity, template.templateIndex);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

        m_entityManager.SetComponentData(entity, template.animation);

        m_entityManager.SetComponentData(entity, new TimeControl
        {
            timeEnd = Time.time + GameGlobals.Random.NextFloat(0.5f),
            index = 0
        });

        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.initialAnimationFrame,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value)
        });

        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, new VehicleLimits
        {
            maxForce = GameGlobals.Random.NextFloat(template.maxForceMin, template.maxForceMax),
            maxSpeed = GameGlobals.Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
        });

        float2 vector2D = GameGlobals.Random.NextFloat2() * 5;
        m_entityManager.SetComponentData(entity, new VehicleVelocity { Value = new float3(vector2D, 0) });
        m_entityManager.SetComponentData(entity, template.separationRadius);
        m_entityManager.SetComponentData(entity, template.separationData);
        m_entityManager.SetComponentData(entity, new Rotation { Value = Quaternion.identity });
        m_entityManager.SetComponentData(entity, template.rectCollider);
        m_entityManager.SetComponentData(entity, template.life);
        m_entityManager.SetComponentData(entity, template.scale);
        m_entityManager.SetComponentData(entity, template.destructionData);
        m_entityManager.SetComponentData(entity, template.damage);

        SpawnShadow(entity, position, template.renderDataIndex - 1, template.shadowAnimationData, template.shadowInitialAnimationFrame, template.shadowScale, template.shadowOffset);

        return entity;
    }

    Tuple<NativeArray<Translation>, int> GetRNDpositionsArray(int amount, float4 spawnRect)
    {
        var translations = new NativeArray<Translation>(amount, Allocator.Temp);
        int entitiesCount = 0;
        int intents = 0;
        float2 leftBottom = new float2(spawnRect.x, spawnRect.y);
        float2 rightTop = new float2(spawnRect.z, spawnRect.w);
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        while (intents < 1000 && entitiesCount < amount)
        {
            float2 pos = GameGlobals.Random.NextFloat2(leftBottom, rightTop);
            float terrainLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.SideLength - 0.5f;
            //If there is no collidable item in the tile corresponding to the position pos,
            //then we can place a NPC there.
            if (pos.x > 0.5f && pos.y > 0.5f && pos.x < terrainLength && pos.y < terrainLength && !JSystemSeparate.m_spatialPartitionSeparateStatic.ContainsKey((int)pos.x + ((int)pos.y) * spatialPartitionMultiplierY))
            {
                translations[entitiesCount] = new Translation { Value = new float3(pos, 0) };
                entitiesCount++;
            }
            intents++;
        }
        return new Tuple<NativeArray<Translation>, int>(translations, entitiesCount);
    }
    
    public int SpawnSimpleNPC(int NPCindex, int amount, float4 spawnRect, float time)
    {
        var positionsArray = GetRNDpositionsArray(amount, spawnRect);
        TemplateSimpleNPC template = CreationalTemplates.m_simpleNPCs[NPCindex];
        var entities = new NativeArray<Entity>(positionsArray.Item2, Allocator.Temp);
        m_entityManager.CreateEntity(m_boidArchetype, entities);
        var renderDataIndex = m_renderDataIndices[template.renderDataIndex - 1];
        var rotation = new Rotation { Value = Quaternion.identity };

        for (int i = 0; i < positionsArray.Item2; i++)
        {
            Entity entity = entities[i];
            float3 position = positionsArray.Item1[i].Value;
            m_entityManager.SetSharedComponentData(entity, renderDataIndex);
            m_entityManager.SetComponentData(entity, template.templateIndex);
            m_entityManager.SetComponentData(entity, template.animation);
            m_entityManager.SetComponentData(entity, new TimeControl
            {
                timeEnd = time + GameGlobals.Random.NextFloat(0.5f),
                index = 0
            });
            m_entityManager.SetComponentData(entity, new RenderFrameData
            {
                frame = template.initialAnimationFrame,
                matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value)
            });

            m_entityManager.SetComponentData(entity, positionsArray.Item1[i]);
            m_entityManager.SetComponentData(entity, new VehicleLimits
            {
                maxForce = GameGlobals.Random.NextFloat(template.maxForceMin, template.maxForceMax),
                maxSpeed = GameGlobals.Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
            });

            float2 vector2D = GameGlobals.Random.NextFloat2() * 5;
            m_entityManager.SetComponentData(entity, new VehicleVelocity { Value = new float3(vector2D, 0) });
            m_entityManager.SetComponentData(entity, template.separationRadius);
            m_entityManager.SetComponentData(entity, template.separationData);
            m_entityManager.SetComponentData(entity, rotation);
            m_entityManager.SetComponentData(entity, template.rectCollider);
            m_entityManager.SetComponentData(entity, template.life);
            m_entityManager.SetComponentData(entity, template.scale);
            m_entityManager.SetComponentData(entity, template.destructionData);
            m_entityManager.SetComponentData(entity, template.damage);

            SpawnShadow(entity, position, template.renderDataIndex - 1, template.shadowAnimationData, template.shadowInitialAnimationFrame, template.shadowScale, template.shadowOffset);
        }
        positionsArray.Item1.Dispose();
        entities.Dispose();
        return positionsArray.Item2;
    }

    public void SpawnSimpleNPC(Position_Index_amount persistentData)
    {
        Entity entity = SpawnSimpleNPC(persistentData.index, persistentData.position);
        m_entityManager.SetComponentData(entity, new Life { Value = persistentData.amount });
    }

    public Entity SpawnNPC(int NPCindex,  float3 position)
    {
        TemplateNPC template = CreationalTemplates.m_NPCs[NPCindex];
        Entity entity = m_entityManager.CreateEntity(m_intelligentBoidArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

        StateAnimationData animationData = JSystemNPC.m_npcStateAnimationData[NPCindex * GameGlobals.NPCstates + (int)NPC_STATE.idle];
        m_entityManager.SetComponentData(entity, new AnimationData
        {
            animationIndex = animationData.animationIndex,
            framesCount = animationData.framesCount
        });

        m_entityManager.SetComponentData(entity, new TimeControl
        {
            timeEnd = Time.time + GameGlobals.Random.NextFloat(0.5f),
            index = 0
        });
        
        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.initialAnimationFrame,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value)
        });
                
        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, new VehicleLimits {
            maxForce = GameGlobals.Random.NextFloat(template.maxForceMin, template.maxForceMax),
            maxSpeed = GameGlobals.Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
        });

        //float2 vector2D = GameGlobals.Random.NextFloat2() * 5;
        //m_entityManager.SetComponentData(entity, new VehicleVelocity { Value = new float3(vector2D, 0) });

        //m_entityManager.RemoveComponent<VehicleVelocity>(entity);

        m_entityManager.SetComponentData(entity, template.separationRadius);
        m_entityManager.SetComponentData(entity, template.separationData);
        m_entityManager.SetComponentData(entity, new Rotation { Value = Quaternion.identity });
        m_entityManager.SetComponentData(entity, template.rectCollider );
        m_entityManager.SetComponentData(entity, template.life);
        m_entityManager.SetComponentData(entity, template.scale );
        m_entityManager.SetComponentData(entity, template.destructionData);
        template.state.endTime = Time.time + GameGlobals.Random.NextFloat(0.5f);
        m_entityManager.SetComponentData(entity, template.state);
        m_entityManager.SetComponentData(entity, template.damage);

        SpawnShadow(entity, position, template.renderDataIndex - 1, template.shadowAnimationData, template.shadowInitialAnimationFrame, template.shadowScale, template.shadowOffset);

        return entity;
    }

    public int SpawnNPC(int NPCindex, int amount, float4 spawnRect, float time)
    {
        var positionsArray = GetRNDpositionsArray(amount, spawnRect);
        TemplateNPC template = CreationalTemplates.m_NPCs[NPCindex];
        var entities = new NativeArray<Entity>(positionsArray.Item2, Allocator.Temp);
        m_entityManager.CreateEntity(m_intelligentBoidArchetype, entities);
        var renderDataIndex = m_renderDataIndices[template.renderDataIndex - 1];
        StateAnimationData stateAnimationData = JSystemNPC.m_npcStateAnimationData[NPCindex * GameGlobals.NPCstates + (int)NPC_STATE.idle];
        var animationData = new AnimationData
        {
            animationIndex = stateAnimationData.animationIndex,
            framesCount = stateAnimationData.framesCount
        };
        var rotation = new Rotation { Value = Quaternion.identity };

        for (int i = 0; i < positionsArray.Item2; i++)
        {
            Entity entity = entities[i];
            float3 position = positionsArray.Item1[i].Value;
            m_entityManager.SetSharedComponentData(entity, renderDataIndex);


            m_entityManager.SetComponentData(entity, animationData);
            m_entityManager.SetComponentData(entity, new TimeControl
            {
                timeEnd = time + GameGlobals.Random.NextFloat(0.5f),
                index = 0
            });
            m_entityManager.SetComponentData(entity, new RenderFrameData
            {
                frame = template.initialAnimationFrame,
                matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value)
            });

            m_entityManager.SetComponentData(entity, positionsArray.Item1[i]);
            m_entityManager.SetComponentData(entity, new VehicleLimits
            {
                maxForce = GameGlobals.Random.NextFloat(template.maxForceMin, template.maxForceMax),
                maxSpeed = GameGlobals.Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
            });

            //m_entityManager.RemoveComponent<VehicleVelocity>(entity);

            m_entityManager.SetComponentData(entity, template.separationRadius);
            m_entityManager.SetComponentData(entity, template.separationData);
            m_entityManager.SetComponentData(entity, rotation);
            m_entityManager.SetComponentData(entity, template.rectCollider);
            m_entityManager.SetComponentData(entity, template.life);
            m_entityManager.SetComponentData(entity, template.scale);
            m_entityManager.SetComponentData(entity, template.destructionData);
            template.state.endTime = time + GameGlobals.Random.NextFloat(0.5f);
            m_entityManager.SetComponentData(entity, template.state);
            m_entityManager.SetComponentData(entity, template.damage);

            SpawnShadow(entity, position, template.renderDataIndex - 1, template.shadowAnimationData, template.shadowInitialAnimationFrame, template.shadowScale, template.shadowOffset);
        }
        positionsArray.Item1.Dispose();
        entities.Dispose();
        return positionsArray.Item2;
    }

    void SpawnShadow(Entity parent, float3 parentPosition, int renderDataIndex, AnimationData shadowAnimationData, Vector4 shadowInitialAnimationFrame, NonUniformScale shadowScale, float3 shadowOffset)
    {
        Entity entity = m_entityManager.CreateEntity(m_shadowArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[renderDataIndex]);

        m_entityManager.SetComponentData(entity, shadowAnimationData);

        m_entityManager.SetComponentData(entity, new TimeControl
        {
            timeEnd = Time.time + GameGlobals.Random.NextFloat(0.5f),
            index = 0
        });

        float3 position = parentPosition + shadowOffset;
        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            offsetZ = shadowOffset.z,
            frame = shadowInitialAnimationFrame,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, shadowScale.Value),
            renderZ = position.z + GameGlobals.instance.m_positionYmultiplier
        });

        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, new Rotation { Value = Quaternion.identity });
        m_entityManager.SetComponentData(entity, shadowScale);
        m_entityManager.SetComponentData(entity, new LocalPosition { Value = shadowOffset });

        m_entityManager.SetComponentData(parent, new ShadowChild { Value = entity });
    }

    public static void SpawnShadow(int index, Entity parent, float3 parentPosition, AnimationData shadowAnimationData, Vector4 shadowInitialAnimationFrame, 
        NonUniformScale shadowScale, float3 shadowOffset, EntityCommandBuffer.Concurrent commandBuffer, float time, EntityArchetype archetype, 
        RenderDataIndex renderDataIndex, float positionYmultiplier)
    {
        Entity entity = commandBuffer.CreateEntity(index, archetype);
        commandBuffer.SetSharedComponent(index, entity, renderDataIndex);

        commandBuffer.SetComponent(index, entity, shadowAnimationData);

        commandBuffer.SetComponent(index, entity, new TimeControl
        {
            timeEnd = time + GameGlobals.Random.NextFloat(0.5f),
            index = 0
        });

        float3 position = parentPosition + shadowOffset;
        commandBuffer.SetComponent(index, entity, new RenderFrameData
        {
            offsetZ = shadowOffset.z,
            frame = shadowInitialAnimationFrame,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, shadowScale.Value),
            renderZ = position.z + positionYmultiplier
        });

        commandBuffer.SetComponent(index, entity, new Translation { Value = position });
        commandBuffer.SetComponent(index, entity, new Rotation { Value = Quaternion.identity });
        commandBuffer.SetComponent(index, entity, shadowScale);
        commandBuffer.SetComponent(index, entity, new LocalPosition { Value = shadowOffset });

        commandBuffer.SetComponent(index, parent, new ShadowChild { Value = entity });
    }

    public void SpawnNPC(Position_Index_amount persistentData)
    {
        Entity entity = SpawnNPC(persistentData.index, persistentData.position);
        m_entityManager.SetComponentData(entity, new Life { Value = persistentData.amount });
    }

    public void SpawnProjectile(int teamID, int projectileID, float3 position, float3 direction, bool playSound)
    {
        TemplateProjectile template = CreationalTemplates.m_projectiles[projectileID];
        if (playSound)
        {
            AudioManager.instance.Play(template.aundioIndex);
        }
        Entity entity = m_entityManager.CreateEntity(m_projectileArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

        m_entityManager.SetComponentData(entity, template.animation);

        Quaternion rotation = Quaternion.AngleAxis(math.atan2(direction.y, direction.x) * Mathf.Rad2Deg, Vector3.forward);

        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.initialAnimationFrame,
            matrix = Matrix4x4.TRS(position, rotation, template.scale.Value)
        });

        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, new VehicleVelocity { Value = direction * template.speed });
        m_entityManager.SetComponentData(entity, new DeathTime { Value = Time.time + template.lifeTime });
        m_entityManager.SetComponentData(entity, new Rotation { Value = rotation });
        m_entityManager.SetComponentData(entity, template.damage);
        m_entityManager.SetComponentData(entity, template.circleCollider);
        m_entityManager.SetComponentData(entity, template.scale);
        m_entityManager.SetComponentData(entity, template.life);

        m_entityManager.SetComponentData(entity, new DestructionData {
            Value = new int4(teamID, template.destructionData, 0)
        });
    }

    public void SpawnSeekerProjectile(int teamID, int projectileID, float3 position, float3 direction)
    {
        TemplateSeekerProjectile template = CreationalTemplates.m_seekerProjectiles[projectileID];
        AudioManager.instance.Play(template.aundioIndex);
        Entity entity = m_entityManager.CreateEntity(m_seekerProjectileArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

        m_entityManager.SetComponentData(entity, template.animation);

        Quaternion rotation = Quaternion.AngleAxis(math.atan2(direction.y, direction.x) * Mathf.Rad2Deg, Vector3.forward);

        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.initialAnimationFrame,
            matrix = Matrix4x4.TRS(position, rotation, template.scale.Value)
        });

        VehicleLimits vehicleLimits = new VehicleLimits
        {
            maxForce = GameGlobals.Random.NextFloat(template.maxForceMin, template.maxForceMax),
            maxSpeed = GameGlobals.Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
        };
        m_entityManager.SetComponentData(entity, vehicleLimits);

        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, new VehicleVelocity { Value = direction * vehicleLimits.maxSpeed });
        m_entityManager.SetComponentData(entity, new DeathTime { Value = Time.time + template.lifeTime });
        m_entityManager.SetComponentData(entity, new Rotation { Value = rotation });
        m_entityManager.SetComponentData(entity, template.damage);
        m_entityManager.SetComponentData(entity, template.circleCollider);
        m_entityManager.SetComponentData(entity, template.scale);
        m_entityManager.SetComponentData(entity, template.life);

        m_entityManager.SetComponentData(entity, new DestructionData
        {
            Value = new int4(teamID, template.destructionData, 0)
        });
    }

    public void SpawnSeekerProjectiles(int teamID, int projectileID, float3 position, float3 direction)
    {
        for (int i = -20; i < 21; i += 20)
        {
            SpawnSeekerProjectile(teamID, projectileID, position, Quaternion.AngleAxis(i, Vector3.forward) * direction);
        }
    }


    /*public void SpawnNPCProjectile(int NPCid, float3 position, float3 direction)
    {
        SpawnProjectile(2, m_npcProjectileIndices[NPCid], position, direction);
    }*/

    public void SpawnExplosion(int explosionID, float3 position)
    {
        TemplateExplosion template = CreationalTemplates.m_explosions[explosionID];
        AudioManager.instance.Play(template.aundioIndex);
        Entity entity = m_entityManager.CreateEntity(m_explosionArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

        m_entityManager.SetComponentData(entity, template.animation);

        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            offsetZ = -1f,
            frame = template.initialAnimationFrame,
            matrix = Matrix4x4.TRS(new Vector3(position.x + template.pivote.x, position.y + template.pivote.y, template.pivote.z), Quaternion.identity, template.scale.Value)
        });

        float time = Time.time;
        m_entityManager.SetComponentData(entity, new Translation { Value = new float3(position.x + template.pivote.x, position.y + template.pivote.y, 0) });
        m_entityManager.SetComponentData(entity, new DeathTime { Value = time + template.lifeTime });
        m_entityManager.SetComponentData(entity, new Rotation { Value = Quaternion.identity });
        m_entityManager.SetComponentData(entity, new TimeControl {timeEnd = time + template.animation.frameDuration, index = 0 });
        m_entityManager.SetComponentData(entity, template.scale);
        m_entityManager.SetComponentData(entity, template.destructionData);
    }

    public void SetEnvironmentalRectCollider(Entity entity, float3 scale, float widthScale)
    {
        m_entityManager.SetComponentData(entity, new RectCollider
        {
            Value = new Vector4(
                -scale.x * 0.5f * widthScale,
                0,
                scale.x * 0.5f * widthScale,
                scale.y
            )
        });
    }

    public Entity SpawnEnvironmentalCollidable(int settingsID, float3 position)
    {
        TemplateEnvironmentalCollidable template = CreationalTemplates.m_collidables[settingsID];
        Entity entity = m_entityManager.CreateEntity(m_environmentalCollidableArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        m_entityManager.SetComponentData(entity, new Translation { Value = position });

        return entity;
    }

    public void SpawnEnvironmentalNonCollidable(int settingsID, float3 position)
    {
        TemplateEnvironmentalNonCollidable template = CreationalTemplates.m_noncollidable[settingsID];
        Entity entity = m_entityManager.CreateEntity(m_environmentalNonCollidableArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        m_entityManager.SetComponentData(entity, new Translation { Value = position });

        position.z = position.y * GameGlobals.instance.m_positionYmultiplier;
        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.sprite,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value),
            renderZ = position.z
        });
    }

    public void SpawnEnvironmentalCollectable(TemplateEnvironmentalCollectable template, float3 position)
    {
        Entity entity = m_entityManager.CreateEntity(m_environmentalCollectableArchetype);
        m_entityManager.SetSharedComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
        m_entityManager.SetComponentData(entity, new Translation { Value = position });
        m_entityManager.SetComponentData(entity, template.collectable);

        position.z = position.y * GameGlobals.instance.m_positionYmultiplier;
        m_entityManager.SetComponentData(entity, new RenderFrameData
        {
            frame = template.sprite,
            matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value),
            renderZ = position.z
        });
    }

    void OnDestroy()
    {
    }
}
