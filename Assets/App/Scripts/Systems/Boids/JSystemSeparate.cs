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
[UpdateAfter(typeof(JSystemSeek))]
[UpdateBefore(typeof(JSystemSetAgentsVelocity))]
//[UpdateAfter(typeof(JSystemSpatialPartition))]
public class JSystemSeparate : JobComponentSystem
{
    public static JSystemSeparate instance;

    /*
     * Populated by:
     *  WoodsGenerator
     * 
     * Contributes to:
     *  Separation of dynamic entities
     *  
     * Changes:
     *  Only by entity destruction on SystemDestroy
    */
    public static NativeHashMap<int, SpatialSeparate> m_spatialPartitionSeparateStatic;
    EntityQuery m_BoidQuery;
    int2[] cellsOffset = { new int2(-1, -1), new int2(0, -1), new int2(1, -1),
                            new int2(-1, 0), new int2(0, 0), new int2(1, 0),
                            new int2(-1, 1), new int2(0, 1), new int2(1, 1)};
    int cellsOffsetIndex;

    protected override void OnCreate()
    {
        instance = this;
        m_BoidQuery = GetEntityQuery(ComponentType.ReadOnly<AccumulatedVelocity>());
    }

    [BurstCompile]
    struct MergeCells : IJobNativeMultiHashMapMergedSharedKeyIndices
    {
        public NativeArray<int> cellIndices;
        public NativeArray<int> cellCount;
        public NativeArray<float3> cellSeparation;

        public void ExecuteFirst(int index)
        {
            var position = cellSeparation[index] / cellCount[index];
            cellIndices[index] = index;
        }

        public void ExecuteNext(int cellIndex, int index)
        {
            cellCount[cellIndex] += 1;
            cellSeparation[cellIndex] = cellSeparation[cellIndex] + cellSeparation[index];
            cellIndices[index] = cellIndex;
        }
    }

    [BurstCompile]
    struct SeparateFromStatic : IJobForEach<AccumulatedVelocity, VehicleVelocity, Translation, VehicleLimits, SeparationRadius, SeparationData>
    {
        [ReadOnly] public NativeHashMap<int, SpatialSeparate> quadrants;
        public float spaceChunkLength;
        public int spatialPartitionMultiplierY;
        public int i, j;
        public float separationFactor;

        public void Execute([WriteOnly]ref AccumulatedVelocity accumulatedVelocity, [ReadOnly]ref VehicleVelocity velocity,
            [ReadOnly]ref Translation location, [ReadOnly]ref VehicleLimits vehicleLimits,
            [ReadOnly]ref SeparationRadius separationRadius, [ReadOnly]ref SeparationData separationData)
        {
            SpatialSeparate spatialPartitionEntity;

            int collisionsCount = 0;
            float3 desire = new float3();
            int keyStatic = (int)(location.Value.x) + i + (int)(location.Value.y + j) * spatialPartitionMultiplierY;
            if (quadrants.ContainsKey(keyStatic))
            {
                spatialPartitionEntity = quadrants[keyStatic];
                if ((separationData.separationGroup & spatialPartitionEntity.separationGroups) != 0)
                {
                    float dist2 = math.distancesq(location.Value, spatialPartitionEntity.location);
                    float r2 = separationRadius.Value * separationRadius.Value + spatialPartitionEntity.separationRadius * spatialPartitionEntity.separationRadius;
                    if (dist2 > 0 && dist2 < r2)
                    {
                        float3 dif = math.normalize(location.Value - spatialPartitionEntity.location);
                        dif.z = 0;
                        dif /= math.sqrt(dist2);
                        desire += dif;
                        collisionsCount++;
                    }
                }
            }

            if (collisionsCount > 0)
            {
                float3 steer = math.normalizesafe(desire / collisionsCount) * vehicleLimits.maxSpeed;
                steer = math.normalizesafe(steer - velocity.Value) * vehicleLimits.maxForce;
                accumulatedVelocity.Value += steer * separationData.intrinsicSeparationWeight * separationFactor;
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        float3 playerAccumulatedVelocity = GameGlobals.EntityManager.GetComponentData<AccumulatedVelocity>(GameGlobals.Player).Value;
        int boidCount = m_BoidQuery.CalculateEntityCount();

        var cells = new NativeMultiHashMap<int, int>(boidCount, Allocator.TempJob);
        var cellIndices = new NativeArray<int>(boidCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
        var cellCount = new NativeArray<int>(boidCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
        var cellSeparation = new NativeArray<float3>(boidCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
        
        var JHcellSeparation = Entities.ForEach((int entityInQueryIndex, in Translation translation, in SeparationRadius separationRadius) =>
        {
            cellSeparation[entityInQueryIndex] = translation.Value;
        }).Schedule(inputDeps);

        var spaceChunkLength = GameGlobals.instance.m_spaceChunkLength;
        var spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        var parrallelCells = cells.AsParallelWriter();

        cellsOffsetIndex = (cellsOffsetIndex + 1) % cellsOffset.Length;
        int i = cellsOffset[cellsOffsetIndex].x;
        int j = cellsOffset[cellsOffsetIndex].y;
        var JHfillCells = Entities.ForEach((int entityInQueryIndex, in Translation translation, in SeparationRadius radius) =>
        {
            //int key = (int)math.hash(new int3(math.floor(translation.Value / spaceChunkLength)));
            int x = (int)(translation.Value.x / spaceChunkLength);
            int y = (int)(translation.Value.y / spaceChunkLength);
            int key = x + i * ((x % 2) - 1) + (y + j * ((y % 2) - 1)) * spatialPartitionMultiplierY;
            parrallelCells.Add(key, entityInQueryIndex);

        }).Schedule(inputDeps);

        var JHinitCellCount = (new MemsetNativeArray<int>
        {
            Source = cellCount,
            Value = 1
        }).Schedule(boidCount, 64, inputDeps);

        var prepareForMergeBarrier = JobHandle.CombineDependencies(JHcellSeparation, JHfillCells, JHinitCellCount);

        var mergeCellsJob = new MergeCells
        {
            cellIndices = cellIndices,
            cellSeparation = cellSeparation,
            cellCount = cellCount
        };
        var mergeCellsJobHandle = mergeCellsJob.Schedule(cells, 64, prepareForMergeBarrier);

        var JHseparate = Entities.WithReadOnly(cellIndices)
            .WithReadOnly(cellCount).WithReadOnly(cellSeparation)
            .ForEach((int entityInQueryIndex, ref AccumulatedVelocity accumulatedVelocity, 
            in Translation translation, in SeparationData separationData,
            in VehicleVelocity velocity, in VehicleLimits vehicleLimits) => {

                var cellIndex = cellIndices[entityInQueryIndex];
                var neighborCount = cellCount[cellIndex];
                var boidsPosition = cellSeparation[cellIndex];

                var desire = math.normalizesafe((translation.Value * neighborCount) - boidsPosition) * vehicleLimits.maxSpeed;

                accumulatedVelocity.Value += desire * separationData.intrinsicSeparationWeight;
                //accumulatedVelocity.Value += steer * separationData.intrinsicSeparationWeight;
                accumulatedVelocity.Value.z = 0;
            }).Schedule(mergeCellsJobHandle);

        JHseparate.Complete();

        GameGlobals.EntityManager.SetComponentData(GameGlobals.Player, new AccumulatedVelocity { Value = float3.zero });
        float3 playerPos = GameGlobals.PlayerPosition;
        //var playerKey = (int)(playerPos.x / spaceChunkLength) + ((int)(playerPos.y / spaceChunkLength)) * spatialPartitionMultiplierY;

        int playerX = (int)(playerPos.x / spaceChunkLength);
        int playerY = (int)(playerPos.y / spaceChunkLength);
        int playerKey = playerX + i * ((playerX % 2) - 1) + (playerY + j * ((playerY % 2) - 1)) * spatialPartitionMultiplierY;

        var cellBoids = cells.GetValuesForKey(playerKey);
        VehicleLimits playerVehicleLimits = GameGlobals.EntityManager.GetComponentData<VehicleLimits>(GameGlobals.Player);
        foreach (var entityInQueryIndex in cellBoids)
        {
            var cellIndex = cellIndices[entityInQueryIndex];
            var neighborCount = cellCount[cellIndex];
            if (neighborCount > 1)
            {
                var boidsPosition = cellSeparation[cellIndex];
                var desire = math.normalizesafe((playerPos * neighborCount) - boidsPosition) * playerVehicleLimits.maxSpeed;

                //var steer = math.normalizesafe(desire - velocity.Value) * vehicleLimits.maxForce;
                playerAccumulatedVelocity += desire * 0.1f;
                playerAccumulatedVelocity.z = 0;
            }
            break;
        }
        GameGlobals.EntityManager.SetComponentData(GameGlobals.Player, new AccumulatedVelocity { Value = playerAccumulatedVelocity });

        var JHdispose = cells.Dispose(JHseparate);

        JHdispose = JobHandle.CombineDependencies(JHdispose, cellIndices.Dispose(JHseparate));
        JHdispose = JobHandle.CombineDependencies(JHdispose, cellSeparation.Dispose(JHseparate));
        JHdispose = JobHandle.CombineDependencies(JHdispose, cellCount.Dispose(JHseparate));

        var job1 = new SeparateFromStatic
        {
            quadrants = m_spatialPartitionSeparateStatic,
            spaceChunkLength = GameGlobals.instance.m_spaceChunkLength,
            spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY,
            i = i,
            j = j,
            separationFactor = 8
        };
        var jh = job1.Schedule(this, JHseparate);


        return jh;
    }

    public static void Clear()
    {
        if (m_spatialPartitionSeparateStatic.IsCreated)
        {
            m_spatialPartitionSeparateStatic.Dispose();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}

