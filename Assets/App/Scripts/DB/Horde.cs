using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Horde : ScriptableObject
{
    public Sprite icon;
    public CollectableSpawnSettings[] collectableSpawns;
    public HordeWave[] waves;

    public float TimeLength
    {
        get
        {
            float value = 0;
            for (int i = 0; i < waves.Length; i++)
            {
                value += waves[i].spawnTimeDelay;
            }
            return value;
        }
    }
}
