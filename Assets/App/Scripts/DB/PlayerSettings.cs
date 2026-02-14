using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSettings : ScriptableObject
{
    public float force;
    public float speed;
    public float separationRadius;
    public int separationGroup = 1;
    public int separationGroups = 1;
    public float life;
    public float scale;
    public SpriteAnimation legsAnimation;
    public SpriteAnimation bodyAnimation;
    public Vector3 bodyLocalPosition;
    public GunSettings[] guns;
    public float[] gunVerticalAnimation;
    public SpriteAnimation shadow;
    public Vector2 shadowScale = new Vector2(1, 1.2f);
    public Vector3 shadowOffset = new Vector3(0, -0.5f, 0);
}
