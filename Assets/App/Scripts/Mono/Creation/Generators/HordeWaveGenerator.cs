using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;
using System;

public class HordeWaveGenerator : MonoBehaviour, IInstantiable, IInitiable
{
    public static HordeWaveGenerator instance;
    public int yieldIntents = 300;
    int m_directionsCount;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        m_directionsCount = Enum.GetNames(typeof(HordeWave.DIRECTION)).Length;
    }

    public void Spawn(TemplateHordeWave wave)
    {
        StartCoroutine(Generate(wave));
    }

    public void Stop()
    {
        StopAllCoroutines();
    }

    float4 GetSpawnSquare(int amount, float unityDensity, HordeWave.DIRECTION direction, float cameraMargin)
    {
        float3 playerPos = GameGlobals.PlayerPosition;
        float cameraHeight = GameGlobals.MainCamera.orthographicSize * 2;
        float cameraWidth = cameraHeight * GameGlobals.MainCamera.aspect;

        float width = 0, height = 0;
        if (direction == HordeWave.DIRECTION.bottom || direction == HordeWave.DIRECTION.top)
        {
            width = cameraWidth;
            height = amount / (unityDensity * cameraWidth);
        }
        else
        {
            height = cameraHeight;
            width = amount / (unityDensity * cameraHeight);
        }

        float4 spawnRect = new float4();
        cameraWidth *= 0.5f;
        cameraHeight *= 0.5f;

        switch (direction)
        {
            case HordeWave.DIRECTION.top:
                spawnRect.x = playerPos.x - cameraWidth;
                spawnRect.y = playerPos.y + cameraHeight + cameraMargin;
                spawnRect.z = playerPos.x + cameraWidth;
                spawnRect.w = playerPos.y + cameraHeight + cameraMargin + height;
                break;
            case HordeWave.DIRECTION.bottom:
                spawnRect.x = playerPos.x - cameraWidth;
                spawnRect.y = playerPos.y - cameraHeight - cameraMargin - height;
                spawnRect.z = playerPos.x + cameraWidth;
                spawnRect.w = playerPos.y - cameraHeight - cameraMargin;
                break;
            case HordeWave.DIRECTION.left:
                spawnRect.x = playerPos.x - cameraWidth - cameraMargin - width;
                spawnRect.y = playerPos.y - cameraHeight;
                spawnRect.z = playerPos.x - cameraWidth - cameraMargin;
                spawnRect.w = playerPos.y + cameraHeight;
                break;
            case HordeWave.DIRECTION.right:
                spawnRect.x = playerPos.x + cameraWidth + cameraMargin;
                spawnRect.y = playerPos.y - cameraHeight;
                spawnRect.z = playerPos.x + cameraWidth + cameraMargin + width;
                spawnRect.w = playerPos.y + cameraHeight;
                break;
        }
        return spawnRect;
    }

    HordeWave.DIRECTION RotateDirectionRight(HordeWave.DIRECTION direction)
    {
        return  (HordeWave.DIRECTION)((int)(direction + 1) % m_directionsCount);
    }

    IEnumerator Generate(TemplateHordeWave wave)
    {

        HordeWave.DIRECTION direction = wave.direction;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        int remainingNPC = wave.amount;
        //int intents = 0;
        float terrainLength = EditionToRuntimeData.instance.DataBase.m_terrainSettings.SideLength - 0.5f;
        while (remainingNPC > 0)
        {
            float4 spawnRect = GetSpawnSquare(remainingNPC, wave.unitDensity, direction, wave.cameraMargin);
            /*
            float2 leftBottom = new float2(spawnRect.x, spawnRect.y);
            float2 rightTop = new float2(spawnRect.z, spawnRect.w);
            while (intents < 1000 && remainingNPC > 0)
            {
                float2 pos = GameGlobals.Random.NextFloat2(leftBottom, rightTop);

                //If there is no collidable item in the tile corresponding to the position pos,
                //then we can place a NPC there.
                if (pos.x > 0.5f && pos.y > 0.5f && pos.x < terrainLength && pos.y < terrainLength && !JSystemSeparate.m_spatialPartitionSeparateStatic.ContainsKey((int)pos.x + ((int)pos.y) * spatialPartitionMultiplierY))
                {
                    if (wave.simpleNPC > -1)
                    {
                        FactoryEntities.instance.SpawnSimpleNPC(wave.simpleNPC, new float3(pos, 0));
                    }
                    else
                    {
                        FactoryEntities.instance.SpawnNPC(wave.NPC, new float3(pos, 0));
                    }
                    remainingNPC--;
                }
                intents++;
            }
            intents = 0;
            */
            if (wave.simpleNPC > -1)
            {
                remainingNPC -= FactoryEntities.instance.SpawnSimpleNPC(wave.simpleNPC, remainingNPC, spawnRect, Time.time);
            }
            else
            {
                remainingNPC -= FactoryEntities.instance.SpawnNPC(wave.NPC, remainingNPC, spawnRect, Time.time);
            }
            
            yield return null;

            //Rotate the spawn direction so, if there are remaining NPC to spawn,
            //We can try to find free tiles in that new direction
            direction = RotateDirectionRight(direction);
        }

        EventManager.DispatchOnEnemySpawnEnd(wave.amount);
    }
}
