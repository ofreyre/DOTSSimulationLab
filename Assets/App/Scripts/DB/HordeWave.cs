using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HordeWave : ScriptableObject
{
    public enum DIRECTION {
        top,
        right,
        bottom,
        left
    }

    public SimpleNPCsettings simpleNPC;
    public NPCsettings NPC;
    public float spawnTimeDelay;
    public float cameraMargin = 1;
    public int amount;
    public DIRECTION direction;
    public float unitDensity;
}
