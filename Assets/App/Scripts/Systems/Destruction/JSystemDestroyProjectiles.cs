using UnityEngine;
using Unity.Entities;
using Unity.Jobs;
using Unity.Burst;
using Unity.Transforms;
using Unity.Collections;
using Unity.Mathematics;

//[UpdateBefore(typeof(JSystemPrerender))]
[UpdateAfter(typeof(JSystemDamage))]
public class JSystemDestroyProjectiles : JobComponentSystem
{
    public static JSystemDestroyProjectiles instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    [BurstCompile]
    struct SetDamage : IJobForEachWithEntity<Damage, Translation, DestructionData, CircleCollider>
    {
        [WriteOnly] public NativeMultiHashMap<int, DestroyData>.ParallelWriter toDestroy;
        public int TODESTROY;

        public void Execute(Entity entity, int index, [ReadOnly]ref Damage damage,
            [ReadOnly]ref Translation location, [ReadOnly]ref DestructionData destructionData
            , [ReadOnly]ref CircleCollider circleCollider)
        {
            toDestroy.Add(TODESTROY, new DestroyData()
            {
                entity = entity,
                location = location.Value,
                projectileLocation = location.Value,
                team = destructionData.Value.x,
                destructionType = destructionData.Value.y,
                explosion = destructionData.Value.z
            });
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        JobHandle jh = inputDeps;
        SetDamage setDamage = new SetDamage()
        {
            toDestroy = SystemDestroy.instance.m_toDestroy.AsParallelWriter(),
            TODESTROY = SystemDestroy.TODESTROY,
        };
        jh = setDamage.Schedule(this, inputDeps);
        jh.Complete();

        Enabled = false;

        return jh;
    }

    public static void Clear()
    {

    }
}
