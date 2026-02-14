using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectileSettings : ScriptableObject
{
    public float lifeTime;
    public float speed;
    public float damage;
    public float circleCollider;
    public float life;
    public float cooldown;
    public float scale;
    public SpriteAnimation animation;
    public ExplosionSettings explosion;
    public AudioClip soundFX;
    public bool addToAudioManager;
    public Sprite icon;
}
