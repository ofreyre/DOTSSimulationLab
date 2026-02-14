using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PersistentPlayer
{
    public int difficulty;
    public SerializableVector3 position;
    public float life;
    public float lifeMax;
    public float maxForce;
    public float maxSpeed;
    public int weapon;
    public int[] projectiles;
    public int hordeIndex;
    public int waveIndex;
    public float hordesTime;
    public float waveTime;
}
