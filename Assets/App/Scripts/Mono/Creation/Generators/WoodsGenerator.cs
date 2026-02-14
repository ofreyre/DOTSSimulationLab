using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;

public class WoodsGenerator : MonoBehaviour, IInstantiable
{
    public static WoodsGenerator instance;
    public float m_noTreeFactor = 100;
    public int m_margin = 5;

    bool m_generating;
    int m_tilesProssesed;
    Dictionary<int, SpatialSeparate> m_separation;
    Dictionary<int, SpatialDamage> m_damage;
    Dictionary<int, SpatialRender> m_render;

    public void InitInstance()
    {
        instance = this;
    }

    public void Run()
    {
        m_separation = new Dictionary<int, SpatialSeparate>();
        m_damage = new Dictionary<int, SpatialDamage>();
        m_render = new Dictionary<int, SpatialRender>();
        StartCoroutine(Generate());
        //Generate();
    }

    public void Clear()
    {
        m_separation = null;
        m_damage = null;
        m_render = null;
    }

    IEnumerator Generate()
    {
        m_tilesProssesed = 0;

        List<Position_Index_amount> persistenceData = new List<Position_Index_amount>();
        m_generating = true;
        StartCoroutine(GenerateInneWoods(persistenceData));
        yield return new WaitWhile(() => m_generating);

        m_generating = true;
        StartCoroutine(GenerateHorizontalMargin(persistenceData, 0));
        yield return new WaitWhile(() => m_generating);

        m_generating = true;
        StartCoroutine(GenerateHorizontalMargin(persistenceData, TerrainGenerator.instance.m_sideLength - m_margin));
        yield return new WaitWhile(() => m_generating);

        m_generating = true;
        StartCoroutine(GenerateVerticalMargin(persistenceData, 0));
        yield return new WaitWhile(() => m_generating);

        m_generating = true;
        StartCoroutine(GenerateVerticalMargin(persistenceData, TerrainGenerator.instance.m_sideLength - m_margin));
        yield return new WaitWhile(() => m_generating);

        PersistenceManager.instance.SaveCollidables(persistenceData);

        if (JSystemSeparate.m_spatialPartitionSeparateStatic.IsCreated)
        {
            JSystemSeparate.m_spatialPartitionSeparateStatic.Dispose();
        }
        JSystemSeparate.m_spatialPartitionSeparateStatic = new NativeHashMap<int, SpatialSeparate>(m_separation.Count, Allocator.Persistent);
        foreach (KeyValuePair<int, SpatialSeparate> kv in m_separation)
        {
            JSystemSeparate.m_spatialPartitionSeparateStatic[kv.Key] = kv.Value;
        }

        if (JSystemSpatialPartition.m_spacialPartitionDamageStatic.IsCreated)
        {
            JSystemSpatialPartition.m_spacialPartitionDamageStatic.Dispose();
        }
        JSystemSpatialPartition.m_spacialPartitionDamageStatic = new NativeHashMap<int, SpatialDamage>(m_damage.Count, Allocator.Persistent);
        foreach (KeyValuePair<int, SpatialDamage> kv in m_damage)
        {
            JSystemSpatialPartition.m_spacialPartitionDamageStatic[kv.Key] = kv.Value;
        }

        if (JSystemSpatialPartition.m_spatialPartitionRenderStatics.IsCreated)
        {
            JSystemSpatialPartition.m_spatialPartitionRenderStatics.Dispose();
        }
        JSystemSpatialPartition.m_spatialPartitionRenderStatics = new NativeHashMap<int, SpatialRender>(m_render.Count, Allocator.Persistent);
        foreach (KeyValuePair<int, SpatialRender> kv in m_render)
        {
            JSystemSpatialPartition.m_spatialPartitionRenderStatics[kv.Key] = kv.Value;
        }

        m_separation.Clear();
        m_damage.Clear();
        m_render.Clear();
        EventManager.DispatchOnFinish();
    }

    IEnumerator GenerateInneWoods(List<Position_Index_amount> persistentData)
    {
        float[] map = TerrainGenerator.instance.m_map;
        int sideLength = TerrainGenerator.instance.m_sideLength;
        float grassProb = TerrainGenerator.instance.m_grassProb;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        float spaceChunkLength = GameGlobals.instance.m_spaceChunkLength;
        float positionYmultiplier = GameGlobals.instance.m_positionYmultiplier;
        float treesIndexRange = 4 / grassProb;
        float2 positionVariation = new float2(0.4f, 0.4f);

        for (int i = m_margin; i < sideLength - m_margin - 1; i+= 2)
        {
            for (int j = m_margin; j < sideLength - m_margin - 1; j+=2)
            {
                int index = i + j * sideLength;
                float mapValue = map[index];
                if (mapValue < grassProb)
                {
                    float r = GameGlobals.Random.NextFloat(math.max(0, mapValue * m_noTreeFactor));
                    if (r < grassProb)
                    {
                        float2 dd = GameGlobals.Random.NextFloat2(-positionVariation, positionVariation);
                        float3 position = new float3(i + 0.5f + dd.x, j + 0.5f + dd.y, 0);
                        int key = (int)position.x + (int)position.y * spatialPartitionMultiplierY;
                        int treeIndex = (int)(r * treesIndexRange);
                        GenerateTree(key, position, treeIndex, 0, persistentData);
                    }
                }
            }
            m_tilesProssesed += sideLength - m_margin * 2;
            if (i % 100 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                yield return null;
            }
        }
        m_generating = false;
    }

    IEnumerator GenerateHorizontalMargin(List<Position_Index_amount> persistentData, int startRow)
    {
        float[] map = TerrainGenerator.instance.m_map;
        int sideLength = TerrainGenerator.instance.m_sideLength;
        float grassProb = TerrainGenerator.instance.m_grassProb;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        float treesIndexRange = 4 / grassProb;
        float2 positionVariation = new float2(0.2f, 0.2f);

        for (int i = 0; i < sideLength; i++)
        {
            for (int j = startRow; j < startRow + m_margin; j++)
            {
                int index = i + j * sideLength;
                float mapValue = map[index];
                float r = GameGlobals.Random.NextFloat(math.max(0, math.min(grassProb, mapValue)));
                float2 dd = GameGlobals.Random.NextFloat2(-positionVariation, positionVariation);
                float3 position = new float3(i + 0.5f + dd.x, j + 0.5f + dd.y, 0);
                int key = (int)position.x + (int)position.y * spatialPartitionMultiplierY;
                int treeIndex = (int)(r * treesIndexRange);
                GenerateTree(key, position, treeIndex, float.MaxValue, persistentData);
            }
            m_tilesProssesed += sideLength;
            if (i % 100 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                yield return null;
            }
        }
        m_generating = false;
    }

    IEnumerator GenerateVerticalMargin(List<Position_Index_amount> persistentData, int startCol)
    {
        float[] map = TerrainGenerator.instance.m_map;
        int sideLength = TerrainGenerator.instance.m_sideLength;
        float grassProb = TerrainGenerator.instance.m_grassProb;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        float treesIndexRange = 4 / grassProb;
        float2 positionVariation = new float2(0.2f, 0.2f);

        for (int i = startCol; i < startCol + m_margin; i++)
        {
            for (int j = m_margin; j < sideLength - m_margin; j++)
            {
                int index = i + j * sideLength;
                float mapValue = map[index];
                float r = GameGlobals.Random.NextFloat(math.max(0, math.min(grassProb, mapValue)));
                float2 dd = GameGlobals.Random.NextFloat2(-positionVariation, positionVariation);
                float3 position = new float3(i + 0.5f + dd.x, j + 0.5f + dd.y, 0);
                int key = (int)position.x + (int)position.y * spatialPartitionMultiplierY;
                int treeIndex = (int)(r * treesIndexRange);
                GenerateTree(key, position, treeIndex, float.MaxValue, persistentData);
            }
            m_tilesProssesed += sideLength;
            if (i % 100 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                yield return null;
            }
        }
        m_generating = false;
    }

    //If life == 0, use template's life
    public void GenerateTree(int key, float3 position, int treeIndex, float life, List<Position_Index_amount> persistenceData)
    {
        float scaleVariation = 0.2f;
        Entity entity = FactoryEntities.instance.SpawnEnvironmentalCollidable(treeIndex, position);
        TemplateEnvironmentalCollidable template = CreationalTemplates.m_collidables[treeIndex];

        float scale = GameGlobals.Random.NextFloat(1 - scaleVariation, 1 + scaleVariation);
        m_separation.Add(key, new SpatialSeparate
        {
            location = position,
            separationRadius = template.separationRadius * scale,
            separationGroups = 1
        });

        m_damage.Add(key, new SpatialDamage
        {
            entity = entity,
            location = position,
            rectCollider = template.rectCollider * scale,
            life = life==0?template.life:life,
            destructionType = template.destructionData.y,
            team = template.destructionData.x
        });

        float3 renderPosition = new float3(position.x, position.y, position.y * GameGlobals.instance.m_positionYmultiplier);
        Vector4 frame = math.select(template.sprite,
            new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w),
            GameGlobals.Random.NextBool());
        m_render.Add(key, new SpatialRender
        {
            location = position,
            renderZ = renderPosition.z,
            renderDataIndex = template.renderDataIndex,
            matrix = Matrix4x4.TRS(renderPosition, Quaternion.identity, template.scale * scale),
            frame = frame
        });

        if (persistenceData != null)
        {
            persistenceData.Add(new Position_Index_amount
            {
                position = position,
                index = treeIndex,
                amount = life == 0 ? template.life : life
            });
        }
    }

    public void GenerateTree(int key, float3 position, int treeIndex, float life,
        NativeHashMap<int, SpatialSeparate> separation,
        NativeHashMap<int, SpatialDamage> damage,
        NativeHashMap<int, SpatialRender> render)
    {
        float scaleVariation = 0.2f;
        Entity entity = FactoryEntities.instance.SpawnEnvironmentalCollidable(treeIndex, position);
        TemplateEnvironmentalCollidable template = CreationalTemplates.m_collidables[treeIndex];

        float scale = GameGlobals.Random.NextFloat(1 - scaleVariation, 1 + scaleVariation);
        separation.Add(key, new SpatialSeparate
        {
            location = position,
            separationRadius = template.separationRadius * scale,
            separationGroups = 1
        });

        damage.Add(key, new SpatialDamage
        {
            entity = entity,
            location = position,
            rectCollider = template.rectCollider * scale,
            life = life,
            destructionType = template.destructionData.y,
            team = template.destructionData.x
        });

        float3 renderPosition = new float3(position.x, position.y, position.y * GameGlobals.instance.m_positionYmultiplier);
        Vector4 frame = math.select(template.sprite,
            new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w),
            GameGlobals.Random.NextBool());
        render.Add(key, new SpatialRender
        {
            location = position,
            renderZ = renderPosition.z,
            renderDataIndex = template.renderDataIndex,
            matrix = Matrix4x4.TRS(renderPosition, Quaternion.identity, template.scale * scale),
            frame = frame
        });
    }

    void OnDestroy()
    {
        //m_quadrants.Dispose();
    }
}
