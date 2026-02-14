using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Entities;
using Unity.Core;

public class GameGlobals : MonoBehaviour, IInstantiable, IInitiable
{

    public static GameGlobals instance;

    public float m_spaceChunkLength = 5;
    public float m_spaceChunkRenderLength = 10;
    public int m_spatialPartitionMultiplierY = 10000;
    public float m_positionYmultiplier = 0.001f;

    public float3 m_playerInitialPosition = new float3(500, 500, 0);
    public Vector3 m_cursorScale;

    public static EntityManager EntityManager;
    public static Entity Player;
    public static Unity.Mathematics.Random Random;
    public static TimeData TimeInfo;
    public static Camera MainCamera;
    public static Transform MainCameraTransform;
    public static Entity GameCursor;
    public const int NPCstates = 4;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        Random = new Unity.Mathematics.Random(1);
        //EntityManager = World.Active.EntityManager;
        EntityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        MainCamera = Camera.main;
        MainCameraTransform = MainCamera.transform;
        EventManager.instance.OnSpeedCollected += OnSpeedCollected;
    }

    static public int PlayerSpatialPartitionKey {
        get {
            float3 pos = EntityManager.GetComponentData<Translation>(Player).Value;
            return (int)(pos.x / instance.m_spaceChunkLength) + (int)(pos.y / instance.m_spaceChunkLength) * instance.m_spatialPartitionMultiplierY;
        }
    }

    static public float3 PlayerPosition { get { return EntityManager.GetComponentData<Translation>(Player).Value; } }

    static public float PlayerCollisionRadius { get { return 0.8f; } }

    public static Vector3 MousePosition
    {
        get
        {
            Vector3 pos = MainCamera.ScreenToWorldPoint(Input.mousePosition);
            pos.z = 0;
            return pos;
        }
    }

    public static Vector3 GetDirectionToMouseNormalized(Vector3 origin)
    {
        return (MousePosition - origin).normalized;
    }

    public static void SetSystemsEnable(bool enable)
    {
        JSCollect.instance.Enabled = enable;
        JSpatialPartitionCollectables.instance.Enabled = enable;
        JSystemDamage.instance.Enabled = enable;
        JSystemDeathTime.instance.Enabled = enable;
        JSystemMove.instance.Enabled = enable;
        JSystemNPC.instance.Enabled = enable;
        JSystemPlayerDamage.instance.Enabled = enable;
        JSystemLocalToWorld.instance.Enabled = enable;
        JSystemPrerender.instance.Enabled = enable;
        JSystemRenderTerrain.instance.Enabled = enable;
        JSystemSeek.instance.Enabled = enable;
        JSystemSeparate.instance.Enabled = enable;
        JSystemAvoidProjectiles.instance.Enabled = enable;
        JSystemSetAgentsVelocity.instance.Enabled = enable;
        JSystemLookAtVelocity.instance.Enabled = enable;
        JSystemSpatialPartition.instance.Enabled = enable;
        JSystemShadowPositions.instance.Enabled = enable;
        JSystemSpriteSheetAnimation.instance.Enabled = enable;
        SystemDestroy.instance.Enabled = enable;
        SystemSpritesRenderer.instance.Enabled = enable;
        SystemRenderCursor.instance.Enabled = enable;
        SystemUserInput.instance.Enabled = enable;

        if (!enable)
        {
            JSystemDestroyProjectiles.instance.Enabled = false;
            JSystemApproximateEnemies.instance.Enabled = false;
            SystemSaveGame.instance.Enabled = false;

            JSystemMapGenerator.instance.Enabled = false;
            JSystemMapLoader.instance.Enabled = false;
        }
    }

    public static void SetDynamicSystemsEnable(bool enable)
    {
        JSCollect.instance.Enabled = enable;
        JSpatialPartitionCollectables.instance.Enabled = enable;
        JSystemDamage.instance.Enabled = enable;
        JSystemDeathTime.instance.Enabled = enable;
        JSystemMove.instance.Enabled = enable;
        JSystemNPC.instance.Enabled = enable;
        JSystemPlayerDamage.instance.Enabled = enable;

        JSystemSeek.instance.Enabled = enable;
        JSystemSeparate.instance.Enabled = enable;
        JSystemSetAgentsVelocity.instance.Enabled = enable;
        JSystemLookAtVelocity.instance.Enabled = enable;

        JSystemSpriteSheetAnimation.instance.Enabled = enable;
        SystemDestroy.instance.Enabled = enable;

        SystemRenderCursor.instance.Enabled = enable;
        SystemUserInput.instance.Enabled = enable;

        JSystemDestroyProjectiles.instance.Enabled = enable;
    }

    void OnSpeedCollected(int index, float amount)
    {
        amount *= EditionToRuntimeData.instance.m_difficultyLevel.playerSpeed;
        VehicleLimits vehicleLimits = EntityManager.GetComponentData<VehicleLimits>(Player);
        float k = (vehicleLimits.maxSpeed + amount) / vehicleLimits.maxSpeed;
        vehicleLimits.maxSpeed += amount;
        vehicleLimits.maxForce *= k;
        EntityManager.SetComponentData(Player, vehicleLimits);
    }
}
