using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;

public class CollectablesGenerator : MonoBehaviour, IInstantiable
{
    public static CollectablesGenerator instance;

    //public Vector3 m_projectilesCenter = new Vector3(500, 500, 0);
    //public float m_projectilesRadius = 10;
    //public float m_projectilesMargin = 2;

    //public Vector3 m_lifesCenter = new Vector3(100, 100, 0);
    //public float m_lifesRadius = 10;
    //public float m_lifesMargin = 2;

    //public Vector3 m_speedsCenter = new Vector3(900, 700, 0);
    //public float m_speedsRadius = 10;
    //public float m_speedsMargin = 2;

    public void InitInstance()
    {
        instance = this;
    }

    public void Run()
    {
        //SpawnProjectiles();
        //SpawnLifes();
        //SpawnSpeeds();
        EventManager.DispatchOnFinish();
    }

    public void Spawn(CollectableSpawn[] collectableSpawns)
    {
        for (int i = 0; i < collectableSpawns.Length; i++)
        {
            CollectableSpawn collectableSpawn = collectableSpawns[i];
            SpawnCollectables(CreationalTemplates.m_collectables[collectableSpawn.collectableIndex], collectableSpawn.amount);
        }
    }

    void SpawnCollectables(TemplateEnvironmentalCollectable template, int amount)
    {
        TerrainSettings settings = EditionToRuntimeData.instance.DataBase.m_terrainSettings;
        float3 center = settings.m_projectilesCenter;
        float radius = settings.m_projectilesRadius - settings.m_projectilesMargin;

        switch (template.type)
        {
            case COLLECTABLE_TYPE.lifeMax:
            case COLLECTABLE_TYPE.life:
                center = settings.m_lifesCenter;
                radius = settings.m_lifesRadius - settings.m_lifesMargin;
                break;

            case COLLECTABLE_TYPE.speed:
                center = settings.m_speedsCenter;
                radius = settings.m_speedsRadius - settings.m_speedsMargin;
                break;

            default:
                break;
        }

        for (int i = 0; i < amount; i++)
        {
            FactoryEntities.instance.SpawnEnvironmentalCollectable(template, center + new float3(UnityEngine.Random.insideUnitCircle * radius, 0));
        }
    }
}
