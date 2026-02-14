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

[UpdateAfter(typeof(SystemSpritesRenderer))]
public class SystemRenderCursor : ComponentSystem
{
    public static SystemRenderCursor instance;

    protected override void OnCreate()
    {
        instance = this;
    }

    protected override void OnUpdate()
    {
        //Cursor
        TemplateEnvironmentalNonCollidable template = CreationalTemplates.m_gameCursor;
        float3 position = GameGlobals.MousePosition + JSystemLocalToWorld.GunRotatedLocalPosition;
        position.z = -5f;
        RenderData renderData = SystemSpritesRenderer.m_renderData[template.renderDataIndex - 1];
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, template.scale.Value);
        Graphics.DrawMesh(renderData.mesh, matrix, renderData.material, 5, GameGlobals.MainCamera);
    }

    public static void Clear()
    {
        //instance.temp_frameArray.Dispose();
        //instance.temp_matrixArray.Dispose();
    }
}
