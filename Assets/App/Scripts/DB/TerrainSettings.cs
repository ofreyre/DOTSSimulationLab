using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TerrainSettings : ScriptableObject
{
    [Header("Terrain")]
    public int m_mapPower_2;
    public Sprite[] m_tiles;
    public Material m_material;
    public float m_grassProb = 0.3f;
    public Sprite[] m_bkgSprites;
    public Material m_bkgMaterial;
    public int m_bkgLength = 8;

    [Header("Collectables")]
    public Vector3 m_projectilesCenter = new Vector3(500, 500, 0);
    public float m_projectilesRadius = 10;
    public float m_projectilesMargin = 2;
    public Vector3 m_lifesCenter = new Vector3(100, 100, 0);
    public float m_lifesRadius = 10;
    public float m_lifesMargin = 2;
    public Vector3 m_speedsCenter = new Vector3(900, 700, 0);
    public float m_speedsRadius = 10;
    public float m_speedsMargin = 2;

    [Header("Woods")]
    public float m_noTreeFactor = 100;
    public int m_margin = 5;
    public int m_density = 3;

    [HideInInspector] public int SideLength;
    [HideInInspector] public int BKGSideLength;
    [HideInInspector] public int TerrainBkgCount;
    [HideInInspector] public int MapTilesCount;
    [HideInInspector] public int TerrainCount;

    public void Init()
    {
        SideLength = (int)Mathf.Pow(2, m_mapPower_2) + 1;
        BKGSideLength = SideLength / m_bkgLength;
        TerrainBkgCount = BKGSideLength * BKGSideLength;
        MapTilesCount = SideLength * SideLength;
        TerrainCount = SideLength * SideLength;
    }
}
