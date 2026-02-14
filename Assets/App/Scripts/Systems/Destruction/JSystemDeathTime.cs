using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

//[DisableAutoCreation]
//[UpdateAfter(typeof(JSystemPrerender))]
public class JSystemDeathTime : JobComponentSystem
{
    public static JSystemDeathTime instance;
    //public NativeMultiHashMap<int, Entity> m_deadEntities;
    EntityQuery m_destroyEntityQuery;

    protected override void OnCreate()
    {
        instance = this;
        //m_deadEntities = new NativeMultiHashMap<int, Entity>(500, Allocator.Persistent);
        m_destroyEntityQuery = GetEntityQuery(
            ComponentType.ReadOnly<DeathTime>(),
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadOnly<DestructionData>()
        );
    }

    [BurstCompile]
    struct KillByAge : IJobForEachWithEntity<DeathTime, Translation, DestructionData>
    {
        public float time;
        public NativeMultiHashMap<int, DestroyData>.ParallelWriter deadEntities;
        public int TODESTROY_ENDTIME;

        public void Execute(Entity e, int i, [ReadOnly]ref DeathTime deathTime, [ReadOnly]ref Translation location, [ReadOnly]ref DestructionData destructionData)
        {
            if (time > deathTime.Value)
            {   
                deadEntities.Add(TODESTROY_ENDTIME, new DestroyData {
                    entity = e, location = location.Value,
                    team = destructionData.Value.x,
                    destructionType = destructionData.Value.y,
                    explosion = destructionData.Value.z
                });
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        KillByAge job = new KillByAge
        {
            //time = Time.time,
            time = (float)Time.ElapsedTime,
            deadEntities = SystemDestroy.instance.m_toDestroy.AsParallelWriter(),
            TODESTROY_ENDTIME = SystemDestroy.TODESTROY_ENDTIME
        };
        var jh = job.Schedule(m_destroyEntityQuery, inputDeps);
        m_destroyEntityQuery.ResetFilter();
        jh.Complete();
        return jh;
    }

    public static void Clear()
    {
        //instance.m_deadEntities.Dispose();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
