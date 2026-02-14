using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameDB : ScriptableObject
{
    public EditionToRuntimeData.DifficultyFactors m_difficultyFactors;
    public TerrainSettings m_terrainSettings;
    public PlayerSettings m_player;
    public CollidableSettings[] m_CollidableSettings;
    public StaticObjectRenderSettings[] m_NonCollidableSettings;
    public StaticObjectRenderSettings[] m_FloorSettings;
    public Horde[] m_hordes;
    public Sprite m_circleSprite;
    public float m_circleScale;

    public Material m_verticalMeshMaterial;
    public Material m_projectileMeshMaterial;
    public Material m_playerBodyMaterial;
    public Material m_cursorMaterial;

    public void Init()
    {
        m_terrainSettings.Init();
    }
}
