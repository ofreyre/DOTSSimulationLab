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
public class JSystemPrerender : JobComponentSystem
{
    public static JSystemPrerender instance;

    List<NativeList<SpatialRender>> m_spatialYArrayArray;
    public static NativeArray<Matrix4x4> m_matrixArray;
    public static NativeArray<Vector4> m_frameArray;
    public static NativeList<Vector2Int> m_renderDataLimitsArray; // (index, length, meshHashCode)

    NativeList<JobHandle> m_jobHandleList;
    //int m_minSpatialYArraySize = 1023 * 2;

    protected override void OnCreate()
    {
        instance = this;
        m_spatialYArrayArray = new List<NativeList<SpatialRender>>(1);
        m_jobHandleList = new NativeList<JobHandle>(Allocator.Persistent);
        m_matrixArray = new NativeArray<Matrix4x4>(0, Allocator.Persistent);
        m_frameArray = new NativeArray<Vector4>(0, Allocator.Persistent);

        m_renderDataLimitsArray = new NativeList<Vector2Int>(Allocator.Persistent);
    }

    [BurstCompile]
    protected struct DescComparer : IComparer<int>
    {
        public int Compare(int a, int b)
        {
            if (a < b)
                return 1;
            else if (a > b)
                return -1;
            else
                return 0;
        }
    }

    [BurstCompile]
    protected struct SortIntArray : IJob
    {
        public NativeArray<int> array;
        public DescComparer comparer;

        public void Execute()
        {
            array.Sort(comparer);
        }
    }

    protected struct LocationComparer : IComparer<SpatialRender>
    {
        public int Compare(SpatialRender a, SpatialRender b)
        {
            if (a.renderZ < b.renderZ)
                return 1;
            else if (a.renderZ > b.renderZ)
                return -1;
            else
                return 0;
        }
    }

    [BurstCompile]
    protected struct SortSpatialY : IJob
    {
        public NativeList<SpatialRender> spatialPartitionYarray;
        public LocationComparer comparer;

        public void Execute()
        {
            spatialPartitionYarray.Sort(comparer);
        }
    }

    [BurstCompile]
    protected struct FillRenderArrays : IJob
    {
        [ReadOnly] public NativeList<SpatialRender> spatialPartitionYarray;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Matrix4x4> matrixArray;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<Vector4> frameArray;
        [NativeDisableContainerSafetyRestriction] [WriteOnly] public NativeArray<int> meshArray;
        public int startIndex;
        public int meshHashCode;

        public void Execute()
        {
            for (int i = 0; i < spatialPartitionYarray.Length; i++)
            {
                SpatialRender data = spatialPartitionYarray[i];
                int index = startIndex + i;
                matrixArray[index] = data.matrix;
                frameArray[index] = data.frame;
                meshArray[index] = data.renderDataIndex;
            }
        }
    }

    [BurstCompile]
    protected struct SetMeshArray : IJob
    {
        [ReadOnly] public NativeArray<int> meshArray;
        [WriteOnly] public NativeList<Vector2Int> renderDataLimitsArray;
        public int meshHashCode;
        public int renderArrayMaxZise;
        public int meshIndex;
        public int meshArrayMaxIndex;

        public void Execute()
        {
            for (int i = 0; i < meshArrayMaxIndex; i++)
            {
                int newMeshHasCode = meshArray[i];
                if (newMeshHasCode != meshHashCode || i - meshIndex + 1 > renderArrayMaxZise)
                {
                    meshHashCode = newMeshHasCode;
                    meshIndex = i;
                    renderDataLimitsArray.Add(new Vector2Int(i, meshHashCode));
                }
            }
        }
    }

    [BurstCompile]
    protected struct KeyValuesToList : IJob
    {
        [ReadOnly]public NativeMultiHashMap<int, SpatialRender> spatialRenderMultiMap;
        [WriteOnly]public NativeList<SpatialRender> list;
        public int key;

        public void Execute()
        {
            SpatialRender spatialRender;
            NativeMultiHashMapIterator<int> quadrantsIterator;
            if (spatialRenderMultiMap.TryGetFirstValue(key, out spatialRender, out quadrantsIterator))
            {
                do
                {
                    list.Add(spatialRender);
                } while (spatialRenderMultiMap.TryGetNextValue(out spatialRender, ref quadrantsIterator));
            }
        }
    }

    [BurstCompile]
    protected struct CopyUniqueKeysToArray : IJob
    {
        [ReadOnly] public NativeArray<int> keysArray;
        [WriteOnly] public NativeArray<int> uniqueKeys;
        public int uniqueKeyCount;

        public void Execute()
        {
            for (int i = 0; i < uniqueKeyCount; i++)
            {
                uniqueKeys[i] = keysArray[i];
            }
        }
    }

    protected override JobHandle OnUpdate(JobHandle inputDeps)
    {
        var uniKeysTuple = JSystemSpatialPartition.m_spatialPartitionRender.GetUniqueKeyArray(Allocator.TempJob);
        var quadrantsKey = new NativeArray<int>(uniKeysTuple.Item2, Allocator.TempJob);
        var fillQuadrantKeys = new CopyUniqueKeysToArray
        {
            keysArray = uniKeysTuple.Item1,
            uniqueKeys = quadrantsKey,
            uniqueKeyCount = uniKeysTuple.Item2
        };
        fillQuadrantKeys.Schedule(inputDeps).Complete();
        uniKeysTuple.Item1.Dispose();

        SortIntArray sortIntArrayJob = new SortIntArray
        {
            array = quadrantsKey,
            comparer = new DescComparer()
        };
        sortIntArrayJob.Schedule(inputDeps).Complete();
        int key;
        if (m_matrixArray.IsCreated)
        {
            m_matrixArray.Dispose();
            m_frameArray.Dispose();
        }

        m_matrixArray = new NativeArray<Matrix4x4>(JSystemSpatialPartition.m_spatialPartitionRender.Count(), Allocator.Persistent);
        m_frameArray = new NativeArray<Vector4>(JSystemSpatialPartition.m_spatialPartitionRender.Count(), Allocator.Persistent);
        var meshArray = new NativeArray<int>(JSystemSpatialPartition.m_spatialPartitionRender.Count(), Allocator.TempJob);
        

        m_jobHandleList.Clear();

        /*if (m_quadrantsKey.Length > 0)
        {
            Debug.Log("############  " + m_quadrantsKey[0] + "   " + m_quadrantsKey[1]);
        }*/

        //for (int i = m_quadrantsKey.Length - 1; i > -1; i--)

        for (int i = 0; i < quadrantsKey.Length; i++)
        {
            var array = new NativeList<SpatialRender>(Allocator.TempJob);
            m_spatialYArrayArray.Add(array);
            key = quadrantsKey[i];
            var jobKeyValuesToList  = new KeyValuesToList
            {
                spatialRenderMultiMap = JSystemSpatialPartition.m_spatialPartitionRender,
                list = array,
                key = key
            };
            m_jobHandleList.Add(jobKeyValuesToList.Schedule(inputDeps));
            //valuesCount += array.Length;

            /*foreach (var value in JSystemSpatialPartition.m_spatialPartitionRender.GetValuesForKey(key))
            {
                array.Add(value);
                valuesCount++;
            }*/

            //if (valuesCount > m_minSpatialYArraySize || i == 0)
            //if (valuesCount > m_minSpatialYArraySize || i == m_quadrantsKey.Length - 1)
            {
                //valuesCount = 0;
                
                

                /*if (i < m_quadrantsKey.Length - 1)
                {
                    array = new NativeList<SpatialRender>(Allocator.TempJob);
                }*/
            }
        }
        JobHandle.CompleteAll(m_jobHandleList);

        m_jobHandleList.Clear();
        int total = 0;
        for (int i = 0; i < quadrantsKey.Length; i++)
        {
            total += m_spatialYArrayArray[i].Length;
            SortSpatialY sortSpatialY = new SortSpatialY
            {
                spatialPartitionYarray = m_spatialYArrayArray[i],
                comparer = new LocationComparer()
            };
            m_jobHandleList.Add(sortSpatialY.Schedule(inputDeps));
            //m_jobHandleList.Add(sortSpatialY.Schedule(inputDeps));
        }

        JobHandle.CompleteAll(m_jobHandleList);
        m_jobHandleList.Clear();

        int startIndex = 0;
        for (int i = 0, n = m_spatialYArrayArray.Count; i < n; i++)
        {
            var array = m_spatialYArrayArray[i];
            FillRenderArrays fillRenderArraysJob = new FillRenderArrays
            {
                spatialPartitionYarray = array,
                matrixArray = m_matrixArray,
                frameArray = m_frameArray,
                meshArray = meshArray,
                startIndex = startIndex
            };
            m_jobHandleList.Add(fillRenderArraysJob.Schedule(inputDeps));
            startIndex += array.Length;
        }
        JobHandle.CompleteAll(m_jobHandleList);
        m_jobHandleList.Clear();

        m_renderDataLimitsArray.Clear();
        SetMeshArray setMeshArrayJob = new SetMeshArray
        {
            meshArray = meshArray,
            renderDataLimitsArray = m_renderDataLimitsArray,
            meshHashCode = -1,
            renderArrayMaxZise = SystemSpritesRenderer.RENDER_ARRAY_MAX_SIZE,
            meshIndex = 0,
            meshArrayMaxIndex = startIndex
        };
        var jh = setMeshArrayJob.Schedule(inputDeps);
        jh.Complete();
        if (meshArray.Length > 0)
        {
            m_renderDataLimitsArray.Add(new Vector2Int(startIndex, meshArray[meshArray.Length - 1]));
        }
        meshArray.Dispose();

        for (int i = 0; i < m_spatialYArrayArray.Count; i++)
        {
            m_spatialYArrayArray[i].Dispose();
        }

        m_spatialYArrayArray.Clear();

        //m_quadrantsKey.Clear();
        quadrantsKey.Dispose();
        return jh;
    }

    public static void Clear()
    {
        if (m_matrixArray.IsCreated)
        {
            m_matrixArray.Dispose();
        }
        if (m_frameArray.IsCreated)
        {
            m_frameArray.Dispose();
        }
        if (m_renderDataLimitsArray.IsCreated)
        {
            m_renderDataLimitsArray.Dispose();
        }
        if (instance.m_jobHandleList.IsCreated)
        {
            instance.m_jobHandleList.Dispose();
        }

        for (int i = 0; i < instance.m_spatialYArrayArray.Count; i++)
        {
            if (instance.m_spatialYArrayArray[i].IsCreated)
            {
                instance.m_spatialYArrayArray[i].Dispose();
            }
        }
        instance.m_spatialYArrayArray.Clear();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clear();
    }
}
