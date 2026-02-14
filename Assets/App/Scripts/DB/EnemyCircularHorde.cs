using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCircularHorde : ScriptableObject
{
    public int NPCid = 0;
    public float minRadius = 20;
    public float distanceBetweenRadii = 10;
    public int numberOfCircles = 100;
    public int NPCperCircle = 50;
}
