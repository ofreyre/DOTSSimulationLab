using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

public class SystemSaveGame : ComponentSystem
{
    public static SystemSaveGame instance;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
        Enabled = false;
    }

    protected override void OnUpdate()
    {
        //Collectables
        List<Position_Index> posIndexList = new List<Position_Index>();
        Entities.ForEach((ref Translation location, ref Collectable collectable) =>
        {
            posIndexList.Add(new Position_Index
            {
                position = location.Value,
                index = collectable.index
            });
        });
        UtilsFileIO.Save(new ArrayPosition_Index { value = posIndexList.ToArray() }, PersistenceManager.instance.RELATIVE_COLLECTABLE);

        //SimpleNPCs
        List<Position_Index_amount> posIndexAmountList = new List<Position_Index_amount>();
        Entities.ForEach((ref Translation location, ref Life life, ref TemplateIndex templateIndex) =>
        {
            posIndexAmountList.Add(new Position_Index_amount
            {
                position = location.Value,
                index = templateIndex.Value,
                amount = life.Value
            });
        });
        UtilsFileIO.Save(new ArrayPosition_Index_amount { value = posIndexAmountList.ToArray() }, PersistenceManager.instance.RELATIVE_SIMPLE_NPC);
        posIndexAmountList.Clear();

        //NPCs
        Entities.ForEach((ref Translation location, ref Life life, ref NPCstate npcState) =>
        {
            posIndexAmountList.Add(new Position_Index_amount
            {
                position = location.Value,
                index = npcState.NPCindex,
                amount = life.Value
            });
        });
        UtilsFileIO.Save(new ArrayPosition_Index_amount { value = posIndexAmountList.ToArray() }, PersistenceManager.instance.RELATIVE_NPC);

        Enabled = false;
        EventManager.DispatchOnGameSaved();
    }

    public NativeArray<Entity> Collectables {
        get {
            return GetEntityQuery(ComponentType.ReadOnly<Collectable>()).ToEntityArray(Allocator.Persistent);
        }
    }

    public int CollectablesCount {
        get {
            return GetEntityQuery(ComponentType.ReadOnly<Collectable>()).CalculateEntityCount();
        }
    }

    public NativeArray<Entity> SimpleNPCs
    {
        get
        {
            return GetEntityQuery(ComponentType.ReadOnly<TemplateIndex>()).ToEntityArray(Allocator.Persistent);
        }
    }

    public int SimpleNPCsCount
    {
        get
        {
            return GetEntityQuery(ComponentType.ReadOnly<TemplateIndex>()).CalculateEntityCount();
        }
    }

    public int NPCsCount
    {
        get
        {
            return GetEntityQuery(ComponentType.ReadOnly<NPCstate>()).CalculateEntityCount();
        }
    }

    public NativeArray<Entity> NPCs
    {
        get
        {
            return GetEntityQuery(ComponentType.ReadOnly<NPCstate>()).ToEntityArray(Allocator.Persistent);
        }
    }

    public static void Clear()
    {

    }
}
