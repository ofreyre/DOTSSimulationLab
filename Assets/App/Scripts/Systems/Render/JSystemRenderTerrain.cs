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

public struct RenderTerrainData
{
    public Matrix4x4 matrix;
    public Vector4 frame;
}

//[DisableAutoCreation]
public class JSystemRenderTerrain : JobComponentSystem
{
    public static JSystemRenderTerrain instance;

    //public static NativeArray<RenderTerrainData> m_terrain;
    public static NativeHashMap<int, RenderTerrainData> m_terrain;
    public static NativeArray<RenderTerrainData> m_terrainBkg;
    public static NativeArray<Matrix4x4> m_matrixArray;
    public static NativeArray<Vector4> m_frameArray;
    public static NativeArray<Matrix4x4> m_bkgMatrixArray;
    public static NativeArray<Vector4> m_bkgFrameArray;

    float m_cameraTop, m_cameraBottom, m_cameraLeft, m_cameraRight;
    Transform m_camera;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    protected override void OnStartRunning()
    {
        Camera camera = Camera.main;
        m_camera = camera.transform;
        m_cameraTop = camera.orthographicSize;
        m_cameraBottom = -camera.orthographicSize;
        m_cameraLeft = -camera.orthographicSize * camera.aspect;
        m_cameraRight = camera.orthographicSize * camera.aspect;

        if (m_matrixArray.IsCreated)
        {
            m_matrixArray.Dispose();
            m_frameArray.Dispose();
            m_bkgMatrixArray.Dispose();
            m_bkgFrameArray.Dispose();

        }
        int widthInTiles = (int)(m_cameraRight - m_cameraLeft) + 2;
        int heightInTiles = (int)(m_cameraTop - m_cameraBottom) + 2;
        m_matrixArray = new NativeArray<Matrix4x4>(widthInTiles * heightInTiles, Allocator.Persistent);
        m_frameArray = new NativeArray<Vector4>(widthInTiles * heightInTiles, Allocator.Persistent);


        widthInTiles = ((int)((m_cameraRight - m_cameraLeft) / EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_bkgLength) + 2);
        widthInTiles = ((int)((m_cameraTop - m_cameraBottom) / EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_bkgLength) + 2);
        m_bkgMatrixArray = new NativeArray<Matrix4x4>(widthInTiles * heightInTiles, Allocator.Persistent);
        m_bkgFrameArray = new NativeArray<Vector4>(widthInTiles * heightInTiles, Allocator.Persistent);
    }

    [BurstCompile]
    protected struct FillRenderArrays : IJob
    {
        [ReadOnly] public NativeHashMap<int, RenderTerrainData> terrain;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Matrix4x4> matrixArray;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Vector4> frameArray;
        public int sideLength;
        public float4 rect;

        public void Execute()
        {
            int i0 = math.max(0, (int)rect.x), i1 = math.min(sideLength, (int)rect.z + 1);
            int j0 = math.max(0, (int)rect.y), j1 = math.min(sideLength, (int)rect.w + 1);
            int k = 0;
            for (int i = i0; i < i1; i++)
            {
                for (int j = j0; j < j1; j++)
                {
                    int key = i + j * sideLength;
                    if (terrain.ContainsKey(key))
                    {
                        RenderTerrainData terrainData = terrain[key];
                        matrixArray[k] = terrainData.matrix;
                        frameArray[k] = terrainData.frame;
                        k++;
                    }
                }
            }
        }
    }

    [BurstCompile]
    protected struct BkgFillRenderArrays : IJob
    {
        [ReadOnly] public NativeArray<RenderTerrainData> terrain;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Matrix4x4> matrixArray;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Vector4> frameArray;
        public int sideLength;
        public float4 rect;

        public void Execute()
        {
            int i0 = math.max(0, (int)rect.x), i1 = math.min(sideLength, (int)rect.z + 1);
            int j0 = math.max(0, (int)rect.y), j1 = math.min(sideLength, (int)rect.w + 1);
            int k = 0;
            for (int i = i0; i < i1; i++)
            {
                for (int j = j0; j < j1; j++)
                {
                    RenderTerrainData terrainData = terrain[i + j * sideLength];
                    matrixArray[k] = terrainData.matrix;
                    frameArray[k] = terrainData.frame;
                    k++;
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float4 rect = new float4(m_camera.position.x + m_cameraLeft, m_camera.position.y + m_cameraBottom,
                m_camera.position.x + m_cameraRight, m_camera.position.y + m_cameraTop);


        var job = new FillRenderArrays
        {
            terrain = m_terrain,
            matrixArray = m_matrixArray,
            frameArray = m_frameArray,
            sideLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.SideLength,
            rect = new float4((int)(m_camera.position.x + m_cameraLeft), (int)(m_camera.position.y + m_cameraBottom),
                m_camera.position.x + m_cameraRight, m_camera.position.y + m_cameraTop)
        };
        var jh = job.Schedule(inputDeps);

        float bkgLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_bkgLength;
        var job1 = new BkgFillRenderArrays
        {
            terrain = m_terrainBkg,
            matrixArray = m_bkgMatrixArray,
            frameArray = m_bkgFrameArray,
            sideLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.BKGSideLength,
            rect = new float4(
                ((int)(m_camera.position.x + m_cameraLeft) / bkgLength), 
                ((int)(m_camera.position.y + m_cameraBottom) / bkgLength),
                ((int)(m_camera.position.x + m_cameraRight) / bkgLength),
                ((int)(m_camera.position.y + m_cameraTop) / bkgLength)
                )
        };
        jh = job1.Schedule(jh);

        jh.Complete();
        return jh;
    }

    public static void Clear()
    {
        if (m_terrain.IsCreated)
        {
            m_terrain.Dispose();
        }
        if (m_matrixArray.IsCreated)
        {
            m_matrixArray.Dispose();
        }
        if (m_frameArray.IsCreated)
        {
            m_frameArray.Dispose();
        }
        if (m_terrainBkg.IsCreated)
        {
            m_terrainBkg.Dispose();
        }
        if (m_bkgMatrixArray.IsCreated)
        {
            m_bkgMatrixArray.Dispose();
        }
        if (m_bkgFrameArray.IsCreated)
        {
            m_bkgFrameArray.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
