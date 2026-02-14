using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyRectHorde : ScriptableObject
{
    public int enemyID = 2;
    public int amount = 1000;
    public Rect rect = new Rect(0,0,100,100);
    public float activationRadius = 100;
    public float deactivationRadius = 150;
}
