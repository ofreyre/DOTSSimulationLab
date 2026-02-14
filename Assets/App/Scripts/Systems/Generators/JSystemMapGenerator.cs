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

[BurstCompile]
public struct GenerateTerrainBkg : IJobParallelFor
{
    [WriteOnly] public NativeArray<RenderTerrainData> terrainBkg;
    [ReadOnly] public int sideLength;
    [ReadOnly] public int tileLength;
    [ReadOnly] public float Z;
    [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<float4> sprites;
    [ReadOnly] public int spritesCount;
    public Unity.Mathematics.Random Random;

    public void Execute(int index)
    {
        terrainBkg[index] = new RenderTerrainData
        {
            matrix = Matrix4x4.TRS(new Vector3((index % sideLength) * tileLength, (index / sideLength) * tileLength, Z), Quaternion.identity, new Vector3(tileLength, tileLength, 1)),
            frame = sprites[Random.NextInt(spritesCount)]
        };
    }
}

public class JSystemMapGenerator : JobComponentSystem
{
    public static JSystemMapGenerator instance;
    public TerrainSettings m_settings;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct GenerateMap : IJob
    {
        public NativeArray<float> map;
        public float randomRange;
        public int mapSideLength;
        public float variation;
        public int randomLength;
        public Unity.Mathematics.Random Random;

        public void Execute()
        {
            for (int sideLength = mapSideLength - 1; sideLength >= 2; sideLength /= 2, variation *= 0.7f)
            {
                int halfSide = sideLength / 2;


                for (int x = 0; x < mapSideLength - 1; x += sideLength)
                {
                    for (int y = 0; y < mapSideLength - 1; y += sideLength)
                    {
                        if (sideLength > randomLength)
                        {
                            map[x + halfSide + (y + halfSide) * mapSideLength] = Random.NextFloat(randomRange);
                        }
                        else
                        {
                            //x, y is upper left corner of square
                            //calculate average of existing corners
                            float avg = map[x + y * mapSideLength] + //top left
                            map[x + sideLength + y * mapSideLength] +//top right
                            map[x + (y + sideLength) * mapSideLength] + //lower left
                            map[x + sideLength + (y + sideLength) * mapSideLength];//lower right
                            avg /= 4.0f;

                            //center is average plus random offset
                            map[x + halfSide + (y + halfSide) * mapSideLength] =
                            //We calculate random value in range of 2h
                            //and then subtract h so the end value is
                            //in the range (-h, +h)
                            avg + Random.NextFloat(-variation, variation);
                        }
                    }
                }
                for (int x = 0; x < mapSideLength - 1; x += halfSide)
                {
                    for (int y = (x + halfSide) % sideLength; y < mapSideLength - 1; y += sideLength)
                    {
                        if (sideLength > randomLength)
                        {
                            map[x + halfSide + (y + halfSide) * mapSideLength] = Random.NextFloat(randomRange);
                            if (x == 0) map[mapSideLength - 1 + y * mapSideLength] = Random.NextFloat(randomRange);
                            if (y == 0) map[x + (mapSideLength - 1) * mapSideLength] = Random.NextFloat(randomRange);
                        }
                        else
                        {
                            //x, y is center of diamond
                            //note we must use mod  and add DATA_SIZE for subtraction 
                            //so that we can wrap around the array to find the corners
                            float avg =
                                map[((x - halfSide + mapSideLength) % mapSideLength) + y * mapSideLength] + //left of center
                                map[((x + halfSide) % mapSideLength) + y * mapSideLength] + //right of center
                                map[x + ((y + halfSide) % mapSideLength) * mapSideLength] + //below center
                                map[x + ((y - halfSide + mapSideLength) % mapSideLength) * mapSideLength]; //above center
                            avg /= 4.0f;

                            //new value = average plus random offset
                            //We calculate random value in range of 2h
                            //and then subtract h so the end value is
                            //in the range (-h, +h)
                            avg += Random.NextFloat(-variation, variation);
                            //update value for center of diamond
                            map[x + y * mapSideLength] = avg;

                            //wrap values on the edges, remove
                            //this and adjust loop condition above
                            //for non-wrapping values.
                            //if (x == 0) map[mapSideLength - 1 + y * mapSideLength] = avg;
                            //if (y == 0) map[x + (mapSideLength - 1) * mapSideLength] = avg;
                        }
                    }
                }
            }

        }
    }

    [BurstCompile]
    struct SetMapCircle:IJob
    {
        [NativeDisableContainerSafetyRestriction] public NativeArray<float> map;
        public int2 center;
        public int radius;
        public int mapSideLength;

        public void Execute()
        {
            int2 start = math.max(new int2(0,0), new int2(center.x - radius, center.y - radius));
            int2 end = math.min(new int2(mapSideLength - 1, mapSideLength - 1), new int2(center.x + radius, center.y + radius));
            float r2 = radius * radius;
            float2 c = center;

            for (int x = start.x; x < end.x; x++)
            {
                for (int y = start.y; y < end.y; y++)
                {   
                    if (math.distancesq(center, new int2(x, y)) < r2)
                    {
                        map[x + y * mapSideLength] = 1;
                    }
                }
            }
        }
    }

    [BurstCompile]
    struct GenerateTerrain : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> map;
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<Vector2Int> neighborhood;
        [ReadOnly] public NativeHashMap<int, Vector4> tileRects;
        [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<int> brushes;
        [WriteOnly] public NativeHashMap<int, RenderTerrainData>.ParallelWriter terrain;
        [WriteOnly] public NativeHashMap<int, Position_Index>.ParallelWriter persistenceData;
        public float Z;
        public int mapSideLength;
        public float grassProbability;

        public void Execute(int index)
        {
            int i = index % mapSideLength;
            int j = index / mapSideLength;
            if (map[index] < grassProbability)
            {
                terrain.TryAdd(index, new RenderTerrainData
                    {
                        matrix = Matrix4x4.TRS(new Vector3(i, j, Z), Quaternion.identity, new Vector3(1, 1, 1)),
                        frame = tileRects[-1]
                    }
                );

                persistenceData.TryAdd(index, new Position_Index
                {
                    position = new Vector3(i, j, Z),
                    index = -1
                });
            }
            else
            {
                int d = 0;
                int tileID = 0;
                for (int k = 0; k < neighborhood.Length; k++)
                {
                    int i0 = i + neighborhood[k].x;
                    if (i0 >= 0 && i0 < mapSideLength)
                    {
                        int j0 = j + neighborhood[k].y;
                        if (j0 >= 0 && j0 < mapSideLength)
                        {
                            d++;
                            if (map[i0 + j0 * mapSideLength] < grassProbability)
                            {
                                tileID = tileID | brushes[k];
                            }
                        }
                    }
                }

                if (tileID != 0)
                {
                    terrain.TryAdd(index, new RenderTerrainData
                    {
                        matrix = Matrix4x4.TRS(new Vector3(i, j, Z), Quaternion.identity, new Vector3(1, 1, 1)),
                        frame = tileRects[tileID]
                    });

                    persistenceData.TryAdd(index, new Position_Index
                    {
                        position = new Vector3(i, j, Z),
                        index = tileID
                    });
                }
            }
        }
    }

    [BurstCompile]
    struct GenerateWoods : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> map;
        [WriteOnly] public NativeMultiHashMap<int, SpatialSeparate>.ParallelWriter separation;
        [WriteOnly] public NativeMultiHashMap<int, SpatialDamage>.ParallelWriter damage;
        [WriteOnly] public NativeMultiHashMap<int, SpatialRender>.ParallelWriter render;
        [WriteOnly] public NativeHashMap<int, Position_Index_amount>.ParallelWriter persistent;
        [ReadOnly] public NativeArray<TemplateEnvironmentalCollidable> templates;
        public float noTreeFactor;
        public float2 positionVariation;
        public int spatialPartitionMultiplierY;
        public float positionYmultiplier;
        public float grassProbability;
        public float treesIndexRange;
        public int mapSideLength;
        public float scaleVariation;
        public int density;
        public int mapSideLength_2;
        public int woodsRadius;
        public Unity.Mathematics.Random Random;

        public void Execute(int index)
        {
            float mapValue = map[index];
            int i = index % mapSideLength;
            int j = index / mapSideLength;
            bool inMargin = math.abs(i - mapSideLength_2) > woodsRadius || math.abs(j - mapSideLength_2) > woodsRadius;

            if (inMargin || (mapValue < grassProbability && i % density == 0 && j % density == 0))
            {
                float r = math.select(Random.NextFloat(math.max(0, mapValue * noTreeFactor)),
                    Random.NextFloat(0, grassProbability),
                    inMargin);

                if (r < grassProbability)
                {
                    float2 dd = Random.NextFloat2(-positionVariation, positionVariation);
                    float3 position = new float3(i + 0.5f + dd.x, j + 0.5f + dd.y, 0);
                    int key = (int)position.x + (int)position.y * spatialPartitionMultiplierY;
                    int treeIndex = (int)(r * treesIndexRange);

                    //GenerateTree(key, position, treeIndex, 0, persistentData);

                    TemplateEnvironmentalCollidable template = templates[treeIndex];

                    float scale = Random.NextFloat(1 - scaleVariation, 1 + scaleVariation);
                    separation.Add(key, new SpatialSeparate
                    {
                        location = position,
                        separationRadius = template.separationRadius * (scale + math.select(0f, 0.5f, inMargin)),
                        separationGroups = 1
                    });

                    float life = math.select(template.life, int.MaxValue, inMargin);
                    damage.Add(key, new SpatialDamage
                    {
                        //entity = entity,
                        location = position,
                        rectCollider = template.rectCollider * scale,
                        life = life,
                        destructionType = template.destructionData.y,
                        team = template.destructionData.x
                    });

                    float3 renderPosition = new float3(position.x, position.y, position.y * positionYmultiplier);
                    Vector4 frame = math.select(template.sprite,
                        new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w),
                        Random.NextBool());
                    render.Add(key, new SpatialRender
                    {
                        location = position,
                        renderZ = renderPosition.z,
                        renderDataIndex = template.renderDataIndex,
                        matrix = Matrix4x4.TRS(renderPosition, Quaternion.identity, template.scale * scale),
                        frame = frame
                    });

                    persistent.TryAdd(key, new Position_Index_amount
                    {
                        position = position,
                        index = treeIndex,
                        amount = life
                    });
                }
            }
        }
    }

    [BurstCompile]
    struct CopyHashMap<T> : IJobNativeMultiHashMapVisitKeyValue<int, T>  where T: struct
    {
        [ReadOnly] public NativeMultiHashMap<int, T> source;
        [WriteOnly] public NativeHashMap<int, T>.ParallelWriter target;

        public void ExecuteNext(int key, T value)
        {
            target.TryAdd(key, value);
        }
    }

    public void InitTerrainData()
    {
        if (m_settings == null)
        {
            m_settings = EditionToRuntimeData.instance.DataBase.m_terrainSettings;
        }


        #region Terrain bkg
        if (JSystemRenderTerrain.m_terrain.IsCreated)
        {
            JSystemRenderTerrain.m_terrainBkg.Dispose();
        }
        JSystemRenderTerrain.m_terrainBkg = new NativeArray<RenderTerrainData>((m_settings.BKGSideLength + 1) * (m_settings.BKGSideLength + 1), Allocator.Persistent);
        #endregion

        #region Terrain
        if (JSystemRenderTerrain.m_terrain.IsCreated)
        {
            JSystemRenderTerrain.m_terrain.Dispose();
        }
        JSystemRenderTerrain.m_terrain = new NativeHashMap<int, RenderTerrainData>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.Persistent);
        #endregion
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        InitTerrainData();
        //int tilesProssesed = 0;

        Unity.Mathematics.Random RND = new Unity.Mathematics.Random((uint)(Time.ElapsedTime * 100));

        NativeArray<float4> sprites = Sprites;
        var JHgenerateTerrainBKG = new GenerateTerrainBkg
        {
            terrainBkg = JSystemRenderTerrain.m_terrainBkg,
            sideLength = m_settings.BKGSideLength,
            tileLength = m_settings.m_bkgLength,
            Z = GameGlobals.MainCameraTransform.position.z + GameGlobals.MainCamera.farClipPlane - 4,
            sprites = sprites,
            spritesCount = sprites.Length,
            Random = RND

        }.Schedule(JSystemRenderTerrain.m_terrainBkg.Length, 50, inputDeps);

        int chunkSize = m_settings.SideLength / 8;
        var map = Map;
        map[0] = map[(m_settings.SideLength - 1) * m_settings.SideLength] = map[m_settings.SideLength - 1] =
              map[m_settings.SideLength - 1 + (m_settings.SideLength - 1) * m_settings.SideLength] = 0.8f;
        int randomLength = (m_settings.SideLength - 1) / (int)math.pow(2, 4);

        var JHfillMap = new GenerateMap
        {
            map = map,
            randomRange = 1,
            mapSideLength = m_settings.SideLength,
            variation = 1,
            randomLength = randomLength,
            Random = RND
        }.Schedule(inputDeps);

        var barrier1 = JobHandle.CombineDependencies(JHgenerateTerrainBKG, JHfillMap);

        //tilesProssesed += TerrainGenerator.instance.TerrainBkgCount + TerrainGenerator.instance.MapTilesCount;
        //EventManager.DispatchOnGenarationAmountChange(tilesProssesed);

        var jobHandleArray = new NativeArray<JobHandle>(3, Allocator.TempJob);
        float3 center = m_settings.m_projectilesCenter;
        jobHandleArray[0] = new SetMapCircle
        {
            map = map,
            center = new int2((int)center.x, (int)center.y),
            radius = (int)m_settings.m_projectilesRadius,
            mapSideLength = m_settings.SideLength

        }.Schedule(barrier1);

        center = m_settings.m_speedsCenter;
        jobHandleArray[1] = new SetMapCircle
        {
            map = map,
            center = new int2((int)center.x, (int)center.y),
            radius = (int)m_settings.m_speedsRadius,
            mapSideLength = m_settings.SideLength

        }.Schedule(barrier1);

        center = m_settings.m_lifesCenter;
        jobHandleArray[2] = new SetMapCircle
        {
            map = map,
            center = new int2((int)center.x, (int)center.y),
            radius = (int)m_settings.m_lifesRadius,
            mapSideLength = m_settings.SideLength

        }.Schedule(barrier1);

        var barrier2 = JobHandle.CombineDependencies(jobHandleArray);
        jobHandleArray.Dispose(barrier2);

        var terrainPersistent = new NativeHashMap<int, Position_Index>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.TempJob);
        var tileRects = TileRects;
        var JHfillTerrain = new GenerateTerrain
        {
            map = map,
            neighborhood = Neighborhood,
            tileRects = tileRects,
            brushes = Brushes,
            terrain = JSystemRenderTerrain.m_terrain.AsParallelWriter(),
            persistenceData = terrainPersistent.AsParallelWriter(),
            Z = GameGlobals.MainCameraTransform.position.z + GameGlobals.MainCamera.farClipPlane - 5,
            mapSideLength = m_settings.SideLength,
            grassProbability = m_settings.m_grassProb,
        }.Schedule(map.Length, 100, barrier2);
        tileRects.Dispose(JHfillTerrain);

        var separation = new NativeMultiHashMap<int, SpatialSeparate>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.TempJob);
        var damage = new NativeMultiHashMap<int, SpatialDamage>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.TempJob);
        var render = new NativeMultiHashMap<int, SpatialRender>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.TempJob);
        var persistent = new NativeHashMap<int, Position_Index_amount>((m_settings.SideLength + 1) * (m_settings.SideLength + 1), Allocator.TempJob);
        var JHfillWoods = new GenerateWoods
        {
            map = map,
            separation = separation.AsParallelWriter(),
            damage = damage.AsParallelWriter(),
            render = render.AsParallelWriter(),
            persistent = persistent.AsParallelWriter(),
            templates = CreationalTemplates.m_collidables,
            noTreeFactor = m_settings.m_noTreeFactor,
            positionVariation = new float2(0.4f, 0.4f),
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier,
            grassProbability = m_settings.m_grassProb,
            treesIndexRange = 4 / m_settings.m_grassProb,
            mapSideLength = m_settings.SideLength,
            scaleVariation = 0.2f,
            density = m_settings.m_density, //2,
            mapSideLength_2 = m_settings.SideLength / 2,
            woodsRadius = m_settings.SideLength / 2 - m_settings.m_margin,
            Random = RND
        }.Schedule(map.Length, 100, barrier2);

        var barrier3 = JobHandle.CombineDependencies(JHfillTerrain, JHfillWoods);
        map.Dispose(barrier3);
        barrier3.Complete();


        PersistenceManager.instance.SaveTerrain(GetValueArray(terrainPersistent));
        terrainPersistent.Dispose();
        PersistenceManager.instance.SaveCollidables(GetValueArray(persistent));
        persistent.Dispose();


        if (JSystemSeparate.m_spatialPartitionSeparateStatic.IsCreated)
        {
            JSystemSeparate.m_spatialPartitionSeparateStatic.Dispose();
        }
        JSystemSeparate.m_spatialPartitionSeparateStatic = new NativeHashMap<int, SpatialSeparate>(separation.Count(), Allocator.Persistent);

        if (JSystemSpatialPartition.m_spacialPartitionDamageStatic.IsCreated)
        {
            JSystemSpatialPartition.m_spacialPartitionDamageStatic.Dispose();
        }
        JSystemSpatialPartition.m_spacialPartitionDamageStatic = new NativeHashMap<int, SpatialDamage>(damage.Count(), Allocator.Persistent);

        if (JSystemSpatialPartition.m_spatialPartitionRenderStatics.IsCreated)
        {
            JSystemSpatialPartition.m_spatialPartitionRenderStatics.Dispose();
        }
        JSystemSpatialPartition.m_spatialPartitionRenderStatics = new NativeHashMap<int, SpatialRender>(render.Count(), Allocator.Persistent);

        var JHcopy1 = new CopyHashMap<SpatialSeparate>
        {
            source = separation,
            target = JSystemSeparate.m_spatialPartitionSeparateStatic.AsParallelWriter()
        }.Schedule(separation, 100, barrier3);

        var JHcopy2 = new CopyHashMap<SpatialDamage>
        {
            source = damage,
            target = JSystemSpatialPartition.m_spacialPartitionDamageStatic.AsParallelWriter()
        }.Schedule(damage, 100, barrier3);

        var JHcopy3 = new CopyHashMap<SpatialRender>
        {
            source = render,
            target = JSystemSpatialPartition.m_spatialPartitionRenderStatics.AsParallelWriter()
        }.Schedule(render, 100, barrier3);

        var barrier4 = JobHandle.CombineDependencies(JHcopy1, JHcopy2, JHcopy3);
        separation.Dispose(barrier4);
        damage.Dispose(barrier4);
        render.Dispose(barrier4);
        barrier4.Complete();

        EventManager.DispatchOnGenarationAmountChange(m_settings.TerrainBkgCount +
            m_settings.MapTilesCount + m_settings.TerrainCount * 2 + 1);

        EventManager.DispatchOnFinish();

        Enabled = false;
        return barrier4;
    }

    public NativeArray<float4> Sprites
    {
        get
        {
            var sprites = new NativeArray<float4>(m_settings.m_bkgSprites.Length, Allocator.TempJob);
            for (int i = 0; i < m_settings.m_bkgSprites.Length; i++)
            {
                sprites[i] = EditionToRuntimeData.GetUVspriteRect(m_settings.m_bkgSprites[i].rect, m_settings.m_bkgSprites[i].texture);
            }
            return sprites;
        }
    }

    NativeArray<Vector2Int> Neighborhood
    {
        get
        {
            var neighborhood = new NativeArray<Vector2Int>(8, Allocator.TempJob);
            neighborhood[0] = new Vector2Int(-1, 1);//top left
            neighborhood[1] = new Vector2Int(0, 1);//top
            neighborhood[2] = new Vector2Int(1, 1);//top right
            neighborhood[3] = new Vector2Int(-1, 0);//left
            neighborhood[4] = new Vector2Int(1, 0);//right
            neighborhood[5] = new Vector2Int(-1, -1);//bottom left
            neighborhood[6] = new Vector2Int(0, -1);//bottom
            neighborhood[7] = new Vector2Int(1, -1);//bottom right
            return neighborhood;
        }
    }

    NativeArray<int> Brushes
    {
        get
        {
            var brushes = new NativeArray<int>(8, Allocator.TempJob);
            brushes[0] = 0b00001000;//top left
            brushes[1] = 0b00001100;//top
            brushes[2] = 0b00000100;//top right
            brushes[3] = 0b00001010;//left
            brushes[4] = 0b00000101;//right
            brushes[5] = 0b00000010;//bottom left
            brushes[6] = 0b00000011;//bottom
            brushes[7] = 0b00000001;//bottom right
            return brushes;
        }
    }

    public static NativeHashMap<int, Vector4> TileRects
    {
        get
        {
            Sprite[] tiles = instance.m_settings.m_tiles;
            float textureWidth = tiles[0].texture.width;
            float textureHeight = tiles[0].texture.height;
            var tileRects = new NativeHashMap<int, Vector4>(10, Allocator.TempJob);
            tileRects.Add(0b00000000, new Vector4(tiles[5].rect.width / textureWidth, tiles[5].rect.height / textureHeight, tiles[5].rect.x / textureWidth, tiles[5].rect.y / textureHeight));//no grass
            tileRects.Add(0b00001000, new Vector4(tiles[13].rect.width / textureWidth, tiles[13].rect.height / textureHeight, tiles[13].rect.x / textureWidth, tiles[13].rect.y / textureHeight));//top left, brushes[0]
            tileRects.Add(0b00001100, new Vector4(tiles[2].rect.width / textureWidth, tiles[2].rect.height / textureHeight, tiles[2].rect.x / textureWidth, tiles[2].rect.y / textureHeight));//top, brushes[1]
            tileRects.Add(0b00000100, new Vector4(tiles[12].rect.width / textureWidth, tiles[12].rect.height / textureHeight, tiles[12].rect.x / textureWidth, tiles[12].rect.y / textureHeight));//top right, brushes[2]
            tileRects.Add(0b00001010, new Vector4(tiles[4].rect.width / textureWidth, tiles[4].rect.height / textureHeight, tiles[4].rect.x / textureWidth, tiles[4].rect.y / textureHeight));//left, brushes[3]
            tileRects.Add(0b00000101, new Vector4(tiles[6].rect.width / textureWidth, tiles[6].rect.height / textureHeight, tiles[6].rect.x / textureWidth, tiles[6].rect.y / textureHeight));//right, brushes[4]
            tileRects.Add(0b00000010, new Vector4(tiles[11].rect.width / textureWidth, tiles[11].rect.height / textureHeight, tiles[11].rect.x / textureWidth, tiles[11].rect.y / textureHeight));//botom left, brushes[5]
            tileRects.Add(0b00000011, new Vector4(tiles[8].rect.width / textureWidth, tiles[8].rect.height / textureHeight, tiles[8].rect.x / textureWidth, tiles[8].rect.y / textureHeight));//botom, brushes[6]
            tileRects.Add(0b00000001, new Vector4(tiles[10].rect.width / textureWidth, tiles[10].rect.height / textureHeight, tiles[10].rect.x / textureWidth, tiles[10].rect.y / textureHeight));//botom right, brushes[7]
            tileRects.Add(0b00001111, new Vector4(tiles[0].rect.width / textureWidth, tiles[0].rect.height / textureHeight, tiles[0].rect.x / textureWidth, tiles[0].rect.y / textureHeight));//Surrounded by grass
            tileRects.Add(0b00001110, new Vector4(tiles[1].rect.width / textureWidth, tiles[1].rect.height / textureHeight, tiles[1].rect.x / textureWidth, tiles[1].rect.y / textureHeight));//top-left corner
            tileRects.Add(0b00001101, new Vector4(tiles[3].rect.width / textureWidth, tiles[3].rect.height / textureHeight, tiles[3].rect.x / textureWidth, tiles[3].rect.y / textureHeight));//top-right corner
            tileRects.Add(0b00001011, new Vector4(tiles[7].rect.width / textureWidth, tiles[7].rect.height / textureHeight, tiles[7].rect.x / textureWidth, tiles[7].rect.y / textureHeight));//bottom-left corner
            tileRects.Add(0b00000111, new Vector4(tiles[9].rect.width / textureWidth, tiles[9].rect.height / textureHeight, tiles[9].rect.x / textureWidth, tiles[9].rect.y / textureHeight));//bottom-right corner
            tileRects.Add(0b00001001, new Vector4(tiles[14].rect.width / textureWidth, tiles[14].rect.height / textureHeight, tiles[14].rect.x / textureWidth, tiles[14].rect.y / textureHeight));//top-left bottom-right diagonal
            tileRects.Add(0b00000110, new Vector4(tiles[15].rect.width / textureWidth, tiles[15].rect.height / textureHeight, tiles[15].rect.x / textureWidth, tiles[15].rect.y / textureHeight));//top-right bottom-left diagonal

            //Grass:
            tileRects.Add(-1, new Vector4(tiles[0].rect.width / textureWidth, tiles[0].rect.height / textureHeight, tiles[0].rect.x / textureWidth, tiles[0].rect.y / textureHeight));
            return tileRects;
        }
    }

    NativeArray<float> Map
    {
        get
        {
            return new NativeArray<float>(m_settings.SideLength * m_settings.SideLength, Allocator.TempJob); ;
        }
    }

    T[] GetValueArray<T>(NativeHashMap<int, T> source) where T : struct
    {
        NativeArray<T> native = source.GetValueArray(Allocator.TempJob);
        T[] array = new T[native.Length];
        NativeArray<T>.Copy(native, 0, array, 0, native.Length);
        native.Dispose();
        return array;
    }
}
