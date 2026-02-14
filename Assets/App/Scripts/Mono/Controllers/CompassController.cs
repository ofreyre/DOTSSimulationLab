using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;

public class CompassController : MonoBehaviour, IInstantiable, IInitiable
{
    public static CompassController instance;

    public Transform m_arrowToProjectiles;
    public Transform m_arrowToLifes;
    public Transform m_arrowToSpeeds;

    Vector3 m_projectilesCenter;
    Vector3 m_lifesCenter;
    Vector3 m_speedsCenter;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        TerrainSettings settings = EditionToRuntimeData.instance.DataBase.m_terrainSettings;
        m_projectilesCenter = settings.m_projectilesCenter;
        m_lifesCenter = settings.m_lifesCenter;
        m_speedsCenter = settings.m_speedsCenter;
    }

    public void UpdateCompass()
    {
        Vector3 playerPos = GameGlobals.PlayerPosition;
        Vector3 direction = playerPos - m_projectilesCenter;
        m_arrowToProjectiles.rotation = Quaternion.LookRotation(Vector3.forward, new Vector3(direction.y, -direction.x, 0));
        direction = playerPos - m_lifesCenter;
        m_arrowToLifes.rotation = Quaternion.LookRotation(Vector3.forward, new Vector3(direction.y, -direction.x, 0));
        direction = playerPos - m_speedsCenter;
        m_arrowToSpeeds.rotation = Quaternion.LookRotation(Vector3.forward, new Vector3(direction.y, -direction.x, 0));
    }
}
