using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TemplateHorde
{
    public Sprite icon;
    public CollectableSpawn[] collectableSpawns;
    public TemplateHordeWave[] waves;
    public float timeLength;

    public float TimeLengthFromWave(int wave)
    {
        if(wave == 0)
        {
            return timeLength;
        }
        float value = 0;
        for(int i= wave; i< waves.Length; i++)
        {
            value += waves[i].spawnTimeDelay;
        }
        return value;
    }
}
