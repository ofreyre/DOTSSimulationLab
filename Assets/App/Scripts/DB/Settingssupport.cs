using System;

public enum NPC_STATE
{
    idle,
    walk,
    attack,
    death
}

[Serializable] public struct NPCstateData
{
    public NPC_STATE state;
    public SpriteAnimation animation;
    public float duration;
}

[Serializable] public struct CollectableSpawn
{
    public int collectableIndex;
    public int amount;
}

[Serializable]
public struct CollectableSpawnSettings
{
    public CollectableSettings settings;
    public int amount;
}

[Serializable] public struct ProjectileProb
{
    public ProjectileSettings projectile;
    public float probability;
    public float shotDistance;
}