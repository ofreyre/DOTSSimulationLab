using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections.LowLevel.Unsafe;

//[DisableAutoCreation]
[UpdateAfter(typeof(JSystemPrerender))]
public class SystemSpritesRenderer : ComponentSystem
{
    public static SystemSpritesRenderer instance;
    public static List<RenderData> m_renderData;

    MaterialPropertyBlock m_materialPropertyBlock;
    Camera m_camera;
    //public static Mesh m_globalMesh;
    public static Mesh[] m_meshes;

    private int m_shaderMainTex_UVid;

    public const int RENDER_ARRAY_MAX_SIZE = 1023;
    private Matrix4x4[] m_matricesForDraw;
    private Vector4[] m_framesForDraw;

    //NativeArray<Vector4> temp_frameArray;
    //NativeArray<Matrix4x4> temp_matrixArray;

    protected override void OnCreate()
    {
        instance = this;
        m_materialPropertyBlock = new MaterialPropertyBlock();
        m_matricesForDraw = new Matrix4x4[RENDER_ARRAY_MAX_SIZE];
        m_framesForDraw = new Vector4[RENDER_ARRAY_MAX_SIZE];
    }

    protected override void OnStartRunning()
    {
        m_camera = Camera.main;
        m_shaderMainTex_UVid = Shader.PropertyToID("_MainTex_UV");
    }

    void RenderArrays(NativeArray<Vector4> frameArray, NativeArray<Matrix4x4> matrixArray)
    {
        int arrayLength = m_framesForDraw.Length;
        int k = 0;
        do
        {
            NativeArray<Matrix4x4>.Copy(matrixArray, k, m_matricesForDraw, 0, math.min(arrayLength, matrixArray.Length - k));
            NativeArray<Vector4>.Copy(frameArray, k, m_framesForDraw, 0, math.min(arrayLength, matrixArray.Length - k));
            m_materialPropertyBlock.SetVectorArray(m_shaderMainTex_UVid, m_framesForDraw);
            Graphics.DrawMeshInstanced(
                TerrainGenerator.m_mesh,
                0,
                EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_material,
                m_matricesForDraw,
                arrayLength,
                m_materialPropertyBlock
            );
            k += arrayLength;
        } while (k < frameArray.Length);
    }

    protected override void OnUpdate()
    {
        int arrayLength;
        NativeArray<Matrix4x4> temp_matrixArray;
        NativeArray<Vector4> temp_frameArray;

        
        //Render bkg terrain
        temp_frameArray = JSystemRenderTerrain.m_bkgFrameArray;
        temp_matrixArray = JSystemRenderTerrain.m_bkgMatrixArray;
        arrayLength = temp_frameArray.Length;
        NativeArray<Matrix4x4>.Copy(temp_matrixArray, 0, m_matricesForDraw, 0, arrayLength);
        NativeArray<Vector4>.Copy(temp_frameArray, 0, m_framesForDraw, 0, arrayLength);
        m_materialPropertyBlock.SetVectorArray(m_shaderMainTex_UVid, m_framesForDraw);
        Graphics.DrawMeshInstanced(
            TerrainGenerator.m_mesh,
            0,
            EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_bkgMaterial,
            m_matricesForDraw,
            arrayLength,
            m_materialPropertyBlock
        );

        //Render terrain
        RenderArrays(JSystemRenderTerrain.m_frameArray, JSystemRenderTerrain.m_matrixArray);

        //Render Shadows
        //RenderArrays(JSystemShadowPositions.m_frameArray, JSystemShadowPositions.m_matrixArray);

        //Render world objects
        var meshLimits = JSystemPrerender.m_renderDataLimitsArray;
        temp_frameArray = JSystemPrerender.m_frameArray;
        temp_matrixArray = JSystemPrerender.m_matrixArray;
        Vector2Int mesh;
        RenderData renderData;
        for (int i = 0, n = meshLimits.Length - 1; i < n; i++)
        {
            mesh = meshLimits[i];
            arrayLength = meshLimits[i + 1].x - mesh.x;
            NativeArray<Matrix4x4>.Copy(temp_matrixArray, mesh.x, m_matricesForDraw, 0, arrayLength);
            NativeArray<Vector4>.Copy(temp_frameArray, mesh.x, m_framesForDraw, 0, arrayLength);
            m_materialPropertyBlock.SetVectorArray(m_shaderMainTex_UVid, m_framesForDraw);
            renderData = m_renderData[mesh.y - 1];
            Graphics.DrawMeshInstanced(
                renderData.mesh,
                0,
                renderData.material,
                m_matricesForDraw,
                arrayLength,
                m_materialPropertyBlock
            );
        }
    }

    public static void Clear()
    {
        //instance.temp_frameArray.Dispose();
        //instance.temp_matrixArray.Dispose();
    }
}
