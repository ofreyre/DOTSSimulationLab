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

//[DisableAutoCreation]
[UpdateAfter(typeof(JSystemSpriteSheetAnimation))]
[UpdateBefore(typeof(JSystemSpatialPartition))]
public class JSystemLocalToWorld : JobComponentSystem
{
    public static JSystemLocalToWorld instance;
    public static Entity legs;
    public static Entity body;
    public static Entity gun;
    public static Matrix4x4 gunLocalMatrix;
    public static float gunLocalPosY;

    static int m_bodyFrame = 0;
    Quaternion playerRotation = Quaternion.identity;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct SetChildWorldTRS : IJobForEach<LocalTranslation, Rotation, NonUniformScale, RenderFrameData, Translation>
    {
        public float3 playerTranslation;
        public Matrix4x4 parentTRS;
        public float positionYmultiplier;

        public void Execute([ReadOnly]ref LocalTranslation localTranslation, [ReadOnly]ref Rotation rotation, [ReadOnly]ref NonUniformScale scale, ref RenderFrameData renderData, ref Translation translation)
        {
            //translation.Value = playerTranslation + localTranslation.Value;
            float3 trans = localTranslation.Value;
            Matrix4x4 child_TRS = parentTRS * Matrix4x4.TRS(trans, rotation.Value, scale.Value);
            renderData.matrix = child_TRS;
            float4 posCol = child_TRS.GetColumn(3);
            translation.Value = new float3(posCol.x, posCol.y, 0);
            renderData.renderZ = posCol.z;
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float3 playerTranslation = GameGlobals.PlayerPosition;
        float3 playerTranslationForRender = new float3(playerTranslation.x, playerTranslation.y, playerTranslation.y * GameGlobals.instance.m_positionYmultiplier);
        Matrix4x4 playerTRS = Matrix4x4.TRS(playerTranslationForRender, playerRotation, Vector3.one);
        var job = new SetChildWorldTRS()
        {
            playerTranslation = playerTranslation,
            parentTRS = playerTRS,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier
        };
        var jh = job.Schedule(this, inputDeps);
        jh.Complete();

        int bodyFrame = BodyTimeControlIndex;
        if (m_bodyFrame != bodyFrame)
        {
            m_bodyFrame = bodyFrame;
            UpdateGunHorizontalAnimation();
        }
        RenderFrameData gunRenderFrameData = GunFrameRenderData;
        gunRenderFrameData.matrix = BodyMatrix * gunLocalMatrix;
        gunRenderFrameData.renderZ = gunRenderFrameData.matrix.GetColumn(3).z;
        GunFrameRenderData = gunRenderFrameData;
        Vector4 gunpos = gunRenderFrameData.matrix.GetColumn(3);
        GunWorldPosition = new float3(gunpos.x, gunpos.y, gunpos.z);
        return jh;
    }

    public static float3 BodyPosition
    {
        get { return GameGlobals.EntityManager.GetComponentData<Translation>(body).Value; }
    }

    public static bool BodyFlipX
    {
        get { return GameGlobals.EntityManager.GetComponentData<RenderFrameData>(body).flipX; }
        set {
            RenderFrameData renderData = GameGlobals.EntityManager.GetComponentData<RenderFrameData>(body);
            GameGlobals.EntityManager.SetComponentData(body,
                new RenderFrameData {
                    frame = renderData.frame,
                    matrix = renderData.matrix,
                    flipX = value
                });

            GunFlipX = value;
        }
    }

    public static bool GunFlipX
    {
        get { return GameGlobals.EntityManager.GetComponentData<RenderFrameData>(gun).flipX; }
        set
        {
            RenderFrameData renderData = GunFrameRenderData;
            TemplateGun template = WeaponController.instance.m_gunTemplate;
            float3 gunPos = template.localPosition;
            if (value)
            {
                renderData.frame = new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w);
                gunPos.x = -gunPos.x;
            }
            else
            {
                renderData.frame = template.sprite;
            }
            GunLocalPosition = gunPos;
            //gunLocalMatrix = Matrix4x4.TRS(gunPos, Quaternion.identity, template.scale.Value);
            renderData.flipX = value;
            GunFrameRenderData = renderData;
            UpdateGunHorizontalAnimation();
        }
    }

    public static void UpdateGunRenderData()
    {
        RenderFrameData renderData = GunFrameRenderData;
        TemplateGun template = WeaponController.instance.m_gunTemplate;
        float3 gunPos = template.localPosition;
        if (renderData.flipX)
        {
            renderData.frame = new float4(-template.sprite.x, template.sprite.y, template.sprite.z + template.sprite.x, template.sprite.w);
            gunPos.x = -gunPos.x;
        }
        else
        {
            renderData.frame = template.sprite;
        }
        GunLocalPosition = gunPos;
        GunFrameRenderData = renderData;
        UpdateGunHorizontalAnimation();
    }

    static void UpdateGunHorizontalAnimation()
    {
        float3 gunLocalPos = GunLocalPosition;
        gunLocalPos.y = gunLocalPosY + WeaponController.instance.GetGunVerticalAnimationY(m_bodyFrame);
        GunLocalPosition = gunLocalPos;
        gunLocalMatrix = Matrix4x4.TRS(GunLocalPosition, Quaternion.identity, WeaponController.instance.m_gunTemplate.scale.Value);
    }

    public static quaternion BodyRotation
    {
        get { return GameGlobals.EntityManager.GetComponentData<Rotation>(body).Value; }
        set { GameGlobals.EntityManager.SetComponentData(body, new Rotation { Value = value }); }
    }

    public static void RotatePlayer(float degrees)
    {
        instance.playerRotation = Quaternion.AngleAxis(degrees, Vector3.forward);
    }

    public static Matrix4x4 BodyMatrix
    {
        get { return GameGlobals.EntityManager.GetComponentData<RenderFrameData>(body).matrix; }
    }

    public int BodyTimeControlIndex
    {
        get { return GameGlobals.EntityManager.GetComponentData<TimeControl>(body).index; }
    }

    public static RenderFrameData GunFrameRenderData {
        get { return GameGlobals.EntityManager.GetComponentData<RenderFrameData>(gun); }
        set { GameGlobals.EntityManager.SetComponentData(gun, value); }
    }

    public static float3 GunWorldPosition {
        get { return GameGlobals.EntityManager.GetComponentData<Translation>(gun).Value; }
        set { GameGlobals.EntityManager.SetComponentData(gun, new Translation { Value = value}); }
    }

    public static float3 GunLocalPosition
    {
        get { return GameGlobals.EntityManager.GetComponentData<LocalTranslation>(gun).Value; }
        set { GameGlobals.EntityManager.SetComponentData(gun, new LocalTranslation { Value = value }); }
    }

    public static Vector3 GunRotatedLocalPosition
    {
        get {
            float3 localPosition = GunLocalPosition;
            Quaternion rotation = GameGlobals.EntityManager.GetComponentData<Rotation>(body).Value;
            return rotation * localPosition;
        }
    }

    public static void Clear()
    {

    }
}
