using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

public class JSystemMapLoader : JobComponentSystem
{
    public static JSystemMapLoader instance;

    EndSimulationEntityCommandBufferSystem endSimulationEntityCommandBufferSystem;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        endSimulationEntityCommandBufferSystem = World.GetOrCreateSystem<EndSimulationEntityCommandBufferSystem>();
    }

    struct GenerateTerrain : IJobParallelFor
    {
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Position_Index> dataSource;
        [WriteOnly] public NativeHashMap<int, RenderTerrainData>.ParallelWriter terrain;
        [ReadOnly] public NativeHashMap<int, Vector4> tileRects;
        public int mapSideLength;

        public void Execute(int index)
        {
            Position_Index persistentData = dataSource[index];
            int key = (int)persistentData.position.x + (int)persistentData.position.y * mapSideLength;
            terrain.TryAdd(key, new RenderTerrainData
            {
                matrix = Matrix4x4.TRS(persistentData.position, Quaternion.identity, new Vector3(1, 1, 1)),
                frame = tileRects[persistentData.index]
            });
        }
    }

    struct GenerateWoods : IJobParallelFor
    {
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Position_Index_amount> dataSource;
        [WriteOnly] public NativeHashMap<int, SpatialSeparate>.ParallelWriter separation;
        [WriteOnly] public NativeHashMap<int, SpatialDamage>.ParallelWriter damage;
        [WriteOnly] public NativeHashMap<int, SpatialRender>.ParallelWriter render;
        [ReadOnly] public NativeArray<TemplateEnvironmentalCollidable> templates;
        public float scaleVariation;
        public int spatialPartitionMultiplierY;
        public float positionYmultiplier;
        public Unity.Mathematics.Random Random;

        public void Execute(int index)
        {
            Position_Index_amount persistentData = dataSource[index];
            //Entity entity = FactoryEntities.instance.SpawnEnvironmentalCollidable(persistentData.index, position);
            TemplateEnvironmentalCollidable template = templates[persistentData.index];
            float3 position = persistentData.position;
            int key = (int)position.x + (int)position.y * spatialPartitionMultiplierY;

            float scale = Random.NextFloat(1 - scaleVariation, 1 + scaleVariation);
            separation.TryAdd(key, new SpatialSeparate
            {
                location = position,
                separationRadius = template.separationRadius * scale,
                separationGroups = 1
            });

            damage.TryAdd(key, new SpatialDamage
            {
                //entity = entity,
                location = position,
                rectCollider = template.rectCollider * scale,
                life = persistentData.amount,
                destructionType = template.destructionData.y,
                team = template.destructionData.x
            });

            float3 renderPosition = new float3(position.x, position.y, position.y * GameGlobals.instance.m_positionYmultiplier);
            Vector4 frame = math.select(template.sprite,
                new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w),
                Random.NextBool());
            render.TryAdd(key, new SpatialRender
            {
                location = position,
                renderZ = renderPosition.z,
                renderDataIndex = template.renderDataIndex,
                matrix = Matrix4x4.TRS(renderPosition, Quaternion.identity, template.scale * scale),
                frame = frame
            });
        }
    }

    struct GenerateCollectable : IJobParallelFor
    {
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Position_Index> dataSource;
        [ReadOnly] public NativeArray<TemplateEnvironmentalCollectable> templates;
        public EntityCommandBuffer.Concurrent commandBuffer;
        public EntityArchetype archetype;
        public RenderDataIndex renderDataIndex;

        public void Execute(int index)
        {
            Position_Index data = dataSource[index];
            float3 position = data.position;
            TemplateEnvironmentalCollectable template = templates[data.index];

            Entity entity = commandBuffer.CreateEntity(index, archetype);

            commandBuffer.SetSharedComponent(index, entity, renderDataIndex);
            //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);
            commandBuffer.SetComponent(index, entity, new Translation { Value = data.position });
            commandBuffer.SetComponent(index, entity, template.collectable);

            position.z = position.y * GameGlobals.instance.m_positionYmultiplier;
            commandBuffer.SetComponent(index, entity, new RenderFrameData
            {
                frame = template.sprite,
                matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value),
                renderZ = position.z
            });
        }
    }

    struct GenerateSimpleNPC : IJobParallelFor
    {
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Position_Index_amount> dataSource;
        [ReadOnly] public NativeArray<TemplateSimpleNPC> templates;
        public EntityCommandBuffer.Concurrent commandBuffer;
        public EntityArchetype archetype;
        public RenderDataIndex renderDataIndex;
        public float time;

        public EntityArchetype shadowArchetype;
        public float positionYmultiplier;
        public Unity.Mathematics.Random Random;

        public void Execute(int index)
        {
            Position_Index_amount data = dataSource[index];
            TemplateSimpleNPC template = templates[data.index];
            Entity entity = commandBuffer.CreateEntity(index, archetype);

            commandBuffer.SetSharedComponent(index, entity, renderDataIndex);


            commandBuffer.SetComponent(index, entity, template.templateIndex);
            //m_entityManager.SetComponentData(entity, m_renderDataIndices[template.renderDataIndex - 1]);

            commandBuffer.SetComponent(index, entity, template.animation);

            commandBuffer.SetComponent(index, entity, new TimeControl
            {
                timeEnd = time + Random.NextFloat(0.5f),
                index = 0
            });

            commandBuffer.SetComponent(index, entity, new RenderFrameData
            {
                frame = template.initialAnimationFrame,
                matrix = Matrix4x4.TRS(data.position, Quaternion.identity, template.scale.Value)
            });

            commandBuffer.SetComponent(index, entity, new Translation { Value = data.position });
            commandBuffer.SetComponent(index, entity, new VehicleLimits
            {
                maxForce = Random.NextFloat(template.maxForceMin, template.maxForceMax),
                maxSpeed = Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
            });

            float2 vector2D = Random.NextFloat2() * 5;
            commandBuffer.SetComponent(index, entity, new VehicleVelocity { Value = new float3(vector2D, 0) });
            commandBuffer.SetComponent(index, entity, template.separationRadius);
            commandBuffer.SetComponent(index, entity, template.separationData);
            commandBuffer.SetComponent(index, entity, new Rotation { Value = Quaternion.identity });
            commandBuffer.SetComponent(index, entity, template.rectCollider);
            commandBuffer.SetComponent(index, entity, new Life { Value = data.amount });
            commandBuffer.SetComponent(index, entity, template.scale);
            commandBuffer.SetComponent(index, entity, template.destructionData);
            commandBuffer.SetComponent(index, entity, template.damage);


            FactoryEntities.SpawnShadow(index, entity, data.position, template.shadowAnimationData, template.shadowInitialAnimationFrame,
            template.shadowScale, template.shadowOffset, commandBuffer, time, shadowArchetype,
            renderDataIndex, positionYmultiplier);
        }
    }

    struct GenerateNPC : IJobParallelFor
    {
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Position_Index_amount> dataSource;
        [ReadOnly] public NativeArray<TemplateNPC> templates;
        public EntityCommandBuffer.Concurrent commandBuffer;
        public EntityArchetype archetype;
        public RenderDataIndex renderDataIndex;
        public float time;

        public EntityArchetype shadowArchetype;
        public float positionYmultiplier;
        public Unity.Mathematics.Random Random;
        public int NPCstates;

        public void Execute(int index)
        {
            Position_Index_amount data = dataSource[index];
            TemplateNPC template = templates[data.index];
            Entity entity = commandBuffer.CreateEntity(index, archetype);
            commandBuffer.SetSharedComponent(index, entity, renderDataIndex);

            StateAnimationData animationData = JSystemNPC.m_npcStateAnimationData[data.index * NPCstates + (int)NPC_STATE.idle];
            commandBuffer.SetComponent(index, entity, new AnimationData
            {
                animationIndex = animationData.animationIndex,
                framesCount = animationData.framesCount
            });

            float timeOffset = Random.NextFloat(0.5f);

            commandBuffer.SetComponent(index, entity, new TimeControl
            {
                timeEnd = time + timeOffset,
                index = 0
            });

            commandBuffer.SetComponent(index, entity, new RenderFrameData
            {
                frame = template.initialAnimationFrame,
                matrix = Matrix4x4.TRS(data.position, Quaternion.identity, template.scale.Value)
            });

            commandBuffer.SetComponent(index, entity, new Translation { Value = data.position });
            commandBuffer.SetComponent(index, entity, new VehicleLimits
            {
                maxForce = Random.NextFloat(template.maxForceMin, template.maxForceMax),
                maxSpeed = Random.NextFloat(template.maxSpeedMin, template.maxSpeedMax)
            });

            commandBuffer.SetComponent(index, entity, template.separationRadius);
            commandBuffer.SetComponent(index, entity, template.separationData);
            commandBuffer.SetComponent(index, entity, new Rotation { Value = Quaternion.identity });
            commandBuffer.SetComponent(index, entity, template.rectCollider);
            commandBuffer.SetComponent(index, entity, template.life);
            commandBuffer.SetComponent(index, entity, template.scale);
            commandBuffer.SetComponent(index, entity, template.destructionData);
            NPCstate state = template.state;
            state.endTime = time + timeOffset;
            commandBuffer.SetComponent(index, entity, template.state);
            commandBuffer.SetComponent(index, entity, template.damage);
            
            FactoryEntities.SpawnShadow(index, entity, data.position, template.shadowAnimationData, template.shadowInitialAnimationFrame,
            template.shadowScale, template.shadowOffset, commandBuffer, time, shadowArchetype,
            renderDataIndex, positionYmultiplier);
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {

        Unity.Mathematics.Random RND = new Unity.Mathematics.Random(1);
        JSystemMapGenerator.instance.InitTerrainData();

        NativeArray<float4> sprites = JSystemMapGenerator.instance.Sprites;
        var JHgenerateTerrainBKG = new GenerateTerrainBkg
        {
            terrainBkg = JSystemRenderTerrain.m_terrainBkg,
            sideLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.BKGSideLength,
            tileLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_bkgLength,
            Z = GameGlobals.MainCameraTransform.position.z + GameGlobals.MainCamera.farClipPlane - 4,
            sprites = sprites,
            spritesCount = sprites.Length,
            Random = RND

        }.Schedule(JSystemRenderTerrain.m_terrainBkg.Length, 50, inputDeps);

        Position_Index[] position_index_source = PersistenceManager.Terrain;
        var position_index_data = new NativeArray<Position_Index>(position_index_source.Length, Allocator.TempJob);
        NativeArray<Position_Index>.Copy(position_index_source, position_index_data);
        NativeHashMap<int, Vector4> tileRects = JSystemMapGenerator.TileRects;
        var JHgenerateTerrain = new GenerateTerrain
        {
            terrain = JSystemRenderTerrain.m_terrain.AsParallelWriter(),
            dataSource = position_index_data,
            tileRects = tileRects,
            mapSideLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.SideLength
        }.Schedule(position_index_data.Length, 50, inputDeps);

        Position_Index_amount[] position_Index_amount_source = PersistenceManager.Collidables;
        var position_Index_amount_data = new NativeArray<Position_Index_amount>(position_Index_amount_source.Length, Allocator.TempJob);
        NativeArray<Position_Index_amount>.Copy(position_Index_amount_source, position_Index_amount_data);

        if (JSystemSeparate.m_spatialPartitionSeparateStatic.IsCreated)
        {
            JSystemSeparate.m_spatialPartitionSeparateStatic.Dispose();
        }
        JSystemSeparate.m_spatialPartitionSeparateStatic = new NativeHashMap<int, SpatialSeparate>(position_Index_amount_data.Length, Allocator.Persistent);

        if (JSystemSpatialPartition.m_spacialPartitionDamageStatic.IsCreated)
        {
            JSystemSpatialPartition.m_spacialPartitionDamageStatic.Dispose();
        }
        JSystemSpatialPartition.m_spacialPartitionDamageStatic = new NativeHashMap<int, SpatialDamage>(position_Index_amount_data.Length, Allocator.Persistent);

        if (JSystemSpatialPartition.m_spatialPartitionRenderStatics.IsCreated)
        {
            JSystemSpatialPartition.m_spatialPartitionRenderStatics.Dispose();
        }
        JSystemSpatialPartition.m_spatialPartitionRenderStatics = new NativeHashMap<int, SpatialRender>(position_Index_amount_data.Length, Allocator.Persistent);

        var JHggenerateWoods = new GenerateWoods
        {
            dataSource = position_Index_amount_data,
            separation = JSystemSeparate.m_spatialPartitionSeparateStatic.AsParallelWriter(),
            damage = JSystemSpatialPartition.m_spacialPartitionDamageStatic.AsParallelWriter(),
            render = JSystemSpatialPartition.m_spatialPartitionRenderStatics.AsParallelWriter(),
            templates = CreationalTemplates.m_collidables,
            scaleVariation = 0.2f,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier,
            Random = RND
        }.Schedule(position_Index_amount_data.Length, 50, inputDeps);

        position_index_source = PersistenceManager.Collectables;
        position_index_data = new NativeArray<Position_Index>(position_index_source.Length, Allocator.TempJob);
        NativeArray<Position_Index>.Copy(position_index_source, position_index_data);
        var JHgenerateCollectables = new GenerateCollectable
        {
            dataSource = position_index_data,
            templates = CreationalTemplates.m_collectables,
            commandBuffer = endSimulationEntityCommandBufferSystem.CreateCommandBuffer().ToConcurrent(),
            archetype = FactoryEntities.instance.m_environmentalCollectableArchetype,
            renderDataIndex = FactoryEntities.instance.m_renderDataIndices[CreationalTemplates.m_collectables[0].renderDataIndex - 1]
        }.Schedule(position_index_data.Length, 50, inputDeps);
        endSimulationEntityCommandBufferSystem.AddJobHandleForProducer(JHgenerateCollectables);

        position_Index_amount_source = PersistenceManager.SimpleNPCs;
        position_Index_amount_data = new NativeArray<Position_Index_amount>(position_Index_amount_source.Length, Allocator.TempJob);
        NativeArray<Position_Index_amount>.Copy(position_Index_amount_source, position_Index_amount_data);
        var JHgenerateSimpleNPC = new GenerateSimpleNPC
        {
            dataSource = position_Index_amount_data,
            templates = CreationalTemplates.m_simpleNPCs,
            commandBuffer = endSimulationEntityCommandBufferSystem.CreateCommandBuffer().ToConcurrent(),
            archetype = FactoryEntities.instance.m_boidArchetype,
            renderDataIndex = FactoryEntities.instance.m_renderDataIndices[CreationalTemplates.m_simpleNPCs[0].renderDataIndex - 1],
            time = (float)Time.ElapsedTime,

            shadowArchetype = FactoryEntities.instance.m_shadowArchetype,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier,
            Random = RND
        }.Schedule(position_Index_amount_data.Length, 50, inputDeps);
        endSimulationEntityCommandBufferSystem.AddJobHandleForProducer(JHgenerateSimpleNPC);

        position_Index_amount_source = PersistenceManager.NPCs;
        position_Index_amount_data = new NativeArray<Position_Index_amount>(position_Index_amount_source.Length, Allocator.TempJob);
        NativeArray<Position_Index_amount>.Copy(position_Index_amount_source, position_Index_amount_data);
        var JHgenerateNPC = new GenerateNPC
        {
            dataSource = position_Index_amount_data,
            templates = CreationalTemplates.m_NPCs,
            commandBuffer = endSimulationEntityCommandBufferSystem.CreateCommandBuffer().ToConcurrent(),
            archetype = FactoryEntities.instance.m_intelligentBoidArchetype,
            renderDataIndex = FactoryEntities.instance.m_renderDataIndices[CreationalTemplates.m_NPCs[0].renderDataIndex - 1],
            time = (float)Time.ElapsedTime,

            shadowArchetype = FactoryEntities.instance.m_shadowArchetype,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier,
            Random = RND,
            NPCstates = GameGlobals.NPCstates
        }.Schedule(position_Index_amount_data.Length, 50, inputDeps);
        endSimulationEntityCommandBufferSystem.AddJobHandleForProducer(JHgenerateNPC);


        NativeArray<JobHandle> handles = new NativeArray<JobHandle>(6, Allocator.TempJob);
        handles[0] = JHgenerateTerrainBKG;
        handles[1] = JHgenerateTerrain;
        handles[2] = JHggenerateWoods;
        handles[3] = JHgenerateCollectables;
        handles[4] = JHgenerateSimpleNPC;
        handles[5] = JHgenerateNPC;

        var barrier = JobHandle.CombineDependencies(handles);
        tileRects.Dispose(barrier);
        handles.Dispose(barrier);
        barrier.Complete();

        EventManager.DispatchOnFinish();
        Enabled = false;
        return barrier;
    }
}
