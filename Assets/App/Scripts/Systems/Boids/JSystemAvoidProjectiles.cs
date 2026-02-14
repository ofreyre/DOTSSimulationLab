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
[UpdateAfter(typeof(JSystemSeparate))]
[UpdateBefore(typeof(JSystemSetAgentsVelocity))]
public class JSystemAvoidProjectiles : JobComponentSystem
{
    public static JSystemAvoidProjectiles instance;

    EntityQuery m_projectilesQuery;
    EntityQuery m_npcQuery;
    int2[] cellsOffset = { new int2(-1, -1), new int2(0, -1), new int2(1, -1),
                            new int2(-1, 0), new int2(0, 0), new int2(1, 0),
                            new int2(-1, 1), new int2(0, 1), new int2(1, 1)};
    int m_cellsOffsetIndex;
    float m_avoidanceCellLength = 5;

    protected override void OnCreate()
    {
        instance = this;
        m_projectilesQuery = GetEntityQuery(
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadOnly<CircleCollider>(),
            ComponentType.ReadOnly<DestructionData>()
            );
        m_npcQuery = GetEntityQuery(
            ComponentType.ReadOnly<Translation>(),
            ComponentType.ReadOnly<NPCstate>(),
            ComponentType.ReadWrite<AccumulatedVelocity>(),
            ComponentType.ReadWrite<SeparationData>(),
            ComponentType.ReadWrite<VehicleLimits>(),
            ComponentType.ReadWrite<VehicleVelocity>()
            );
    }

    struct SetCellsAvoidance : IJobForEach<Translation, DestructionData>
    {
        public NativeMultiHashMap<int, float3>.ParallelWriter avoidanceCells;
        public float avoidanceCellLength;
        public int spatialPartitionMultiplierY;
        public float4 limitsRect;
        public int team;
        public int i, j;

        public void Execute([ReadOnly]ref Translation location, [ReadOnly]ref DestructionData destructionData)
        {
            if (destructionData.Value.x == team)
            {
                if (limitsRect.x < location.Value.x && location.Value.x < limitsRect.z &&
                    limitsRect.y < location.Value.y && location.Value.y < limitsRect.w)
                {
                    int x = (int)(location.Value.x / avoidanceCellLength);
                    int y = (int)(location.Value.y / avoidanceCellLength);
                    int key = x + i * ((x % 2) - 1) + (y + j * ((y % 2) - 1)) * spatialPartitionMultiplierY;
                    avoidanceCells.Add(key, location.Value);
                }
            }
        }
    }

    struct InitCellsAvoidanceMaps : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> keys;
        [NativeDisableParallelForRestriction]
        public NativeHashMap<int, float3> avoidanceSum;
        [NativeDisableParallelForRestriction]
        public NativeHashMap<int, int> avoidanceCount;

        public void Execute(int i)
        {
            int key = keys[i];
            avoidanceSum[key] = float3.zero;
            avoidanceCount[key] = 0;
        }
    }

    struct FillCellsAvoidanceMaps : IJobNativeMultiHashMapVisitKeyValue<int, float3>
    {
        [NativeDisableParallelForRestriction]
        public NativeHashMap<int, float3> avoidanceSum;
        [NativeDisableParallelForRestriction]
        public NativeHashMap<int, int> avoidanceCount;

        public void ExecuteNext(int key, float3 position)
        {
            avoidanceSum[key] = avoidanceSum[key] + position;
            avoidanceCount[key] = avoidanceCount[key] + 1;
        }
    }

    struct ApplyAvoidance : IJobForEach<Translation, AccumulatedVelocity, SeparationData, VehicleLimits, VehicleVelocity>
    {
        [ReadOnly] public NativeHashMap<int, float3> avoidanceSum;
        [ReadOnly] public NativeHashMap<int, int> avoidanceCount;
        public float avoidanceCellLength;
        public int spatialPartitionMultiplierY;
        public float4 limitsRect;
        public float3 target;
        public int i, j;

        public void Execute([ReadOnly] ref Translation location, ref AccumulatedVelocity accumulatedVelocity, 
            [ReadOnly] ref SeparationData separationData, [ReadOnly] ref VehicleLimits limits,
            [ReadOnly] ref VehicleVelocity velocity)
        {
            if (limitsRect.x < location.Value.x && location.Value.x < limitsRect.z &&
                limitsRect.y < location.Value.y && location.Value.y < limitsRect.w)
            {
                int x = (int)(location.Value.x / avoidanceCellLength);
                int y = (int)(location.Value.y / avoidanceCellLength);
                int key = x + i * ((x % 2) - 1) + (y + j * ((y % 2) - 1)) * spatialPartitionMultiplierY;
                if (avoidanceSum.ContainsKey(key))
                {

                    var desire = math.normalizesafe((location.Value * avoidanceCount[key]) - avoidanceSum[key]);
                    var steer = math.normalizesafe(desire - velocity.Value) * limits.maxForce;
                    desire.z = 0;

                    float3 desired = target - location.Value;
                    float d2 = desired.x * desired.x + desired.y * desired.y;
                    desired = math.normalizesafe(desired) * limits.maxSpeed;
                    float3 seek = desired - velocity.Value;
                    float sqrMag2 = math.dot(seek, seek);
                    if (sqrMag2 > limits.maxForce * limits.maxForce)
                    {
                        seek = math.normalizesafe(seek) * limits.maxForce;
                    }
                    seek.z = 0;
                    accumulatedVelocity.Value = seek + desire * separationData.intrinsicAvoidanceWeight;
                }
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        var dependencies = inputDeps;
        m_cellsOffsetIndex = (m_cellsOffsetIndex + 1) % cellsOffset.Length;
        int i = cellsOffset[m_cellsOffsetIndex].x;
        int j = cellsOffset[m_cellsOffsetIndex].y;

        //int i = 0;
        //int j = 0;

        var avoidanceCells = new NativeMultiHashMap<int, float3>(m_projectilesQuery.CalculateEntityCount(), Allocator.TempJob);

        dependencies = new SetCellsAvoidance
        {
            avoidanceCells = avoidanceCells.AsParallelWriter(),
            avoidanceCellLength = m_avoidanceCellLength,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            limitsRect = JSystemSpatialPartition.instance.DamageRectLimits,
            team = 1,
            i = i,
            j = j
        }.Schedule(m_projectilesQuery, inputDeps);
        dependencies.Complete();

        if (avoidanceCells.Count() > 0)
        {
            var cellKeys = avoidanceCells.GetUniqueKeyArray(Allocator.TempJob);
            var avoidanceSum = new NativeHashMap<int, float3>(cellKeys.Item2, Allocator.TempJob);
            var avoidanceCount = new NativeHashMap<int, int>(cellKeys.Item2, Allocator.TempJob);
            var JHinitCellsAvoidanceMaps = new InitCellsAvoidanceMaps
            {
                keys = cellKeys.Item1,
                avoidanceSum = avoidanceSum,
                avoidanceCount = avoidanceCount
            }.Schedule(cellKeys.Item2, 64, dependencies);
            cellKeys.Item1.Dispose(JHinitCellsAvoidanceMaps);

            var JHfillCellsAvoidanceMaps = new FillCellsAvoidanceMaps
            {
                avoidanceSum = avoidanceSum,
                avoidanceCount = avoidanceCount
            }.Schedule(avoidanceCells, 64, JHinitCellsAvoidanceMaps);

            dependencies = new ApplyAvoidance
            {
                avoidanceSum = avoidanceSum,
                avoidanceCount = avoidanceCount,
                avoidanceCellLength = m_avoidanceCellLength,
                spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
                limitsRect = JSystemSpatialPartition.instance.DamageRectLimits,
                target = GameGlobals.PlayerPosition,
                i = i,
                j = j
            }.Schedule(m_npcQuery, JHfillCellsAvoidanceMaps);
            avoidanceSum.Dispose(dependencies);
            avoidanceCount.Dispose(dependencies);
        }
        avoidanceCells.Dispose(dependencies);

        return dependencies;
    }
}
