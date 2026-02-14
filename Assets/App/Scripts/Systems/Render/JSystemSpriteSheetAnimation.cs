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
[UpdateBefore(typeof(JSystemSpatialPartition))]
public class JSystemSpriteSheetAnimation : JobComponentSystem
{
    public static JSystemSpriteSheetAnimation instance;
    public static NativeArray<Vector4> m_animationSprites;

    EntityQuery m_spriteSheetsEntityQuery;

    protected override void OnCreate()
    {
        instance = this;
        m_spriteSheetsEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadWrite<TimeControl>(),
            ComponentType.ReadWrite<Rotation>(),
            ComponentType.ReadWrite<NonUniformScale>(),
            ComponentType.ReadWrite<RenderFrameData>(),
            ComponentType.ReadWrite<AnimationData>()
        );
    }

    [BurstCompile]
    struct SpriteSheetAnimation : IJobForEach<Translation, TimeControl, Rotation, NonUniformScale, RenderFrameData, AnimationData>
    {
        [NativeDisableContainerSafetyRestriction] [ReadOnly] public NativeArray<Vector4> animationSprites;
        public float time;
        public float positionYmultiplier;
        public float4 limitsRect;

        public void Execute([ReadOnly]ref Translation ts, ref TimeControl tc, [ReadOnly]ref Rotation ro, [ReadOnly]ref NonUniformScale s, [WriteOnly]ref RenderFrameData render, [ReadOnly]ref AnimationData animation)
        {
            if (ts.Value.x > limitsRect.x && ts.Value.x < limitsRect.z && ts.Value.y > limitsRect.y && ts.Value.y < limitsRect.w)
            {
                if (tc.timeEnd < time)
                {
                    float4 frame = animationSprites[animation.animationIndex + tc.index];
                    tc.timeEnd = time + animation.frameDuration;
                    tc.index = (tc.index + 1) % animation.framesCount;
                    render.frame = math.select(frame, new float4(-frame.x, frame.y, frame.z + frame.x, frame.w), render.flipX);
                }
                render.renderZ = (ts.Value.y + render.offsetZ) * positionYmultiplier;
                render.matrix = Matrix4x4.TRS(new Vector3(ts.Value.x, ts.Value.y, render.renderZ), ro.Value, s.Value);
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        JobHandle jh = inputDeps;
        var job = new SpriteSheetAnimation()
        {
            animationSprites = m_animationSprites,
            time = (float)Time.ElapsedTime,
            positionYmultiplier = GameGlobals.instance.m_positionYmultiplier,
            limitsRect = JSystemSpatialPartition.instance.RenderCameraLimits
        };
        jh = job.Schedule(this, jh);
        return jh;
    }

    public static void Clear()
    {
        if (m_animationSprites.IsCreated)
        {
            m_animationSprites.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
