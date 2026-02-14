using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class GameState_Load : State
{
    enum STATE
    {
        idle,
        terrainBkg,
        load
    }

    STATE state;
    STATE prevState;
    int totalGenerationCount;

    void OnEnable()
    {
        GameGlobals.SetSystemsEnable(false);
        EventManager.instance.OnStateFinish += Run;
        EventManager.instance.OnGenarationAmountChange += OnGenarationAmountChange;
        state = STATE.idle;
        prevState = state;

        LoaderController.instance.MaxValue = EditionToRuntimeData.instance.DataBase.m_terrainSettings.TerrainBkgCount + 
            PersistenceManager.instance.LoadItemsCount;
        LoaderController.instance.Value = 0;
        LoaderController.instance.Visible = true;
        totalGenerationCount = 0;

        PersistentPlayer persistentPlayer = PersistenceManager.instance.LoadPlayer();
        EditionToRuntimeData.DifficultyLevel = persistentPlayer.difficulty;
        GetComponent<EditionToRuntimeData>().Run();
        SpawnPlayer(persistentPlayer);

        JSystemMapLoader.instance.Enabled = true;
        //Run();
    }

    void Run()
    {
        /*switch (state)
        {
            case STATE.idle:
                state = STATE.terrainBkg;
                TerrainGenerator.instance.RunForBkg();
                break;
            case STATE.terrainBkg:
                state = STATE.load;
                PersistenceManager.instance.Load();
                break;
            case STATE.load:
                Exit();
                break;
        }*/

        switch (state)
        {
            case STATE.idle:
                StartCoroutine(_Exit());
                break;
        }
    }

    public void OnGenarationAmountChange(int amount)
    {
        if (prevState != state)
        {
            totalGenerationCount = (int)LoaderController.instance.Value;
            prevState = state;
        }
        LoaderController.instance.Value = totalGenerationCount + amount;
    }

    IEnumerator _Exit()
    {
        yield return null;
        Exit();
    }

    protected override void Exit()
    {
        JSpatialPartitionCollectables.instance.Enabled = true;
        //TerrainGenerator.instance.Clear();
        //WoodsGenerator.instance.Clear();
        EventManager.instance.OnStateFinish -= Run;
        EventManager.instance.OnGenarationAmountChange -= OnGenarationAmountChange;
        LoaderController.instance.Visible = false;
        GameGlobals.SetSystemsEnable(true);
        base.Exit();
    }

    void SpawnPlayer(PersistentPlayer persistentPlayer)
    {
        GameGlobals.Player = FactoryEntities.instance.SpawnPlayer(persistentPlayer.position);
        PlayerLifeController.instance.MaxValue = persistentPlayer.lifeMax;
        PlayerLifeController.instance.Value = persistentPlayer.life;
        WeaponController.instance.PostInit(persistentPlayer);

        VehicleLimits limits = GameGlobals.EntityManager.GetComponentData<VehicleLimits>(GameGlobals.Player);
        limits.maxForce = persistentPlayer.maxForce;
        limits.maxSpeed = persistentPlayer.maxSpeed;
        GameGlobals.EntityManager.SetComponentData(GameGlobals.Player, limits);

        PersistentItemCounts NPCcount = PersistenceManager.instance.Counts;
        EnemiesCountController.instance.EnemiesCount = NPCcount.simpleNPCs + NPCcount.NPCs;

        GameState_Play.instance.SetHorde(persistentPlayer.hordeIndex, persistentPlayer.waveIndex, false, persistentPlayer.hordesTime, persistentPlayer.waveTime);
    }
}
