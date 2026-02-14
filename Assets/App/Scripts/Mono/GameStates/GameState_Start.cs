using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class GameState_Start : State
{
    enum STATE {
        idle,
        terrain,
        woods,
        player
    }

    STATE state;
    STATE prevState;
    int totalGenerationCount;

    void OnEnable()
    {
        PersistenceManager.instance.CleanGame();
        GameGlobals.SetSystemsEnable(false);
        EventManager.instance.OnStateFinish += Run;
        EventManager.instance.OnGenarationAmountChange += OnGenarationAmountChange;
        state = STATE.idle;
        prevState = state;
        GetComponent<EditionToRuntimeData>().Run();
        LoaderController.instance.MaxValue = EditionToRuntimeData.instance.DataBase.m_terrainSettings.TerrainBkgCount +
            EditionToRuntimeData.instance.DataBase.m_terrainSettings.MapTilesCount +
            EditionToRuntimeData.instance.DataBase.m_terrainSettings.TerrainCount * 2 + 1; //+ 1 for the player, 
        LoaderController.instance.Value = 0;
        LoaderController.instance.Visible = true;
        EnemiesCountController.instance.EnemiesCount = 0;
        totalGenerationCount = 0;
        Run();
    }

    void Run()
    {
        /*
        switch (state)
        {
            case STATE.idle:
                state = STATE.terrain;
                TerrainGenerator.instance.Run();
                break;
            case STATE.terrain:
                state = STATE.woods;
                WoodsGenerator.instance.Run();
                break;
            case STATE.woods:
                SpawnPlayer();
                Exit();
                break;
        }
        */

        switch (state)
        {
            case STATE.idle:
                state = STATE.terrain;
                JSystemMapGenerator.instance.Enabled = true;
                break;
            case STATE.terrain:
                SpawnPlayer();
                Exit();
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

    public void SpawnPlayer()
    {
        GameGlobals.Player = FactoryEntities.instance.SpawnPlayer(GameGlobals.instance.m_playerInitialPosition);
        PlayerLifeController.instance.UpdateMaxLife();
        PlayerLifeController.instance.UpdateLife();
        WeaponController.instance.PostInit();
        GameState_Play.instance.SetHorde(0, 0, true, 0, 0);
        LoaderController.instance.Value++;
    }

    protected override void Exit()
    {
        LoaderController.instance.Visible = false;
        //TerrainGenerator.instance.Clear();
        //WoodsGenerator.instance.Clear();
        EventManager.instance.OnStateFinish -= Run;
        EventManager.instance.OnGenarationAmountChange -= OnGenarationAmountChange;
        GameGlobals.SetSystemsEnable(true);
        base.Exit();
    }
}
