using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Entities;

public class EditionToRuntimeData : MonoBehaviour, IInstantiable, IInitiable
{
    public static EditionToRuntimeData instance;

    [System.Serializable]
    public struct DifficultyFactors
    {
        public float playerSpeed;
        public float enemySpeed;
        public float enemyLife;
        public float enemyDamage;
    }

    public GameDB[] difficultiesDataBase;
    [HideInInspector] public GameDB DataBase;

    List<SimpleNPCsettings> m_simpleNpcSettingsList;
    List<NPCsettings> m_npcSettingsList;
    List<ProjectileSettings> m_projectilesSettings;
    List<SeekerProjectileSettings> m_seekerProjectilesSettings;
    List<ExplosionSettings> m_explosionSettings;
    List<Vector4> m_temp_animationSprites;
    List<GunSettings> m_gunSettingsList;
    Dictionary<SpriteAnimation, AnimationData> m_animationIndices;
    //[SerializeField] List<Sprite> m_spritesDebug = new List<Sprite>();

    /* Store sequencially the animation data of each state of each NPC:
     * NPC0-idle, NPC0-walk, NPC0-attack, NPC0-death
     * NPC1-idle, NPC1-walk, NPC1-attack, NPC1-death
     * 
     * Because all NPC have the same number of states
     * the data is stores in a predictable way.
     * 
     * Because of m_npcStateAnimationData predictability
     * we have a biyective function (NPC index, state) -> ( (NPC index) * (Number of states) + state )
    */
    List<StateAnimationData> m_npcStateAnimationData;
    Dictionary<int, List<NPCprojectileData>> m_npcProjectiles;

    List<CollectableSettings> m_collectableSettings;
    List<CollectableSettings> m_collectableProjectileSettings;


    int m_currentSpriteIndex;
    [HideInInspector] public DifficultyFactors m_difficultyLevel;
    public static int DifficultyLevel;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        DataBase.Init();
    }

    public void Run()
    {
        DataBase = difficultiesDataBase[DifficultyLevel];
        m_difficultyLevel = DataBase.m_difficultyFactors;
        InitBuffers();
        TerrainGenerator.m_mesh = GetQuad(Vector3.zero, Vector3.up, Vector3.up + Vector3.right, Vector3.right);
        SetRenderData();
        SetAnimationSprites();
        InitCreationalTemplate();
        SetTemplates();

        //Fill sprite animations for job system
        JSystemSpriteSheetAnimation.m_animationSprites = new NativeArray<Vector4>(m_temp_animationSprites.ToArray(), Allocator.Persistent);

        DestroyBuffers();
    }

    void InitBuffers()
    {
        m_simpleNpcSettingsList = new List<SimpleNPCsettings>();
        m_npcSettingsList = new List<NPCsettings>();
        m_projectilesSettings = new List<ProjectileSettings>();
        m_seekerProjectilesSettings = new List<SeekerProjectileSettings>();
        m_explosionSettings = new List<ExplosionSettings>();
        m_temp_animationSprites = new List<Vector4>();
        m_gunSettingsList = new List<GunSettings>();
        m_animationIndices = new Dictionary<SpriteAnimation, AnimationData>();
        //m_spritesDebug = new List<Sprite>();
        m_npcStateAnimationData = new List<StateAnimationData>();
        m_npcProjectiles = new Dictionary<int, List<NPCprojectileData>>();
        m_collectableSettings = new List<CollectableSettings>();
        m_collectableProjectileSettings = new List<CollectableSettings>();
    }

    void DestroyBuffers()
    {
        m_simpleNpcSettingsList = null;
        m_npcSettingsList = null;
        m_projectilesSettings = null;
        m_seekerProjectilesSettings = null;
        m_explosionSettings = null;
        m_temp_animationSprites = null;
        m_gunSettingsList = null;
        m_animationIndices = null;
        //m_spritesDebug = new List<Sprite>();
        m_npcStateAnimationData = null;
        m_npcProjectiles = null;
        m_collectableSettings = null;
        m_collectableProjectileSettings = null;
    }

    void SetRenderData()
    {
        Mesh verticalMesh = GetQuad(new Vector3(-0.5f, 0f), new Vector3(-0.5f, 1f), new Vector3(0.5f, 1f), new Vector3(0.5f, 0f));
        Mesh projectileMesh = GetQuad(new Vector3(-0.7f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.3f, 0.5f), new Vector3(0.3f, -0.5f));
        Mesh centeredMesh = GetQuad(new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f));

        SystemSpritesRenderer.m_renderData = new List<RenderData>();
        FactoryEntities.instance.m_renderDataIndices = new List<RenderDataIndex>();

        /* For:
         * NPCs
         * Environmental: Collidables, non-collidables, floor, collectables
         * Player: weapons, legs
         */
        SystemSpritesRenderer.m_renderData.Add(new RenderData
        {
            mesh = verticalMesh,
            material = DataBase.m_verticalMeshMaterial
        });
        FactoryEntities.instance.m_renderDataIndices.Add(new RenderDataIndex { Value = 1 });

        /* For:
         * Projectiles
         */
        SystemSpritesRenderer.m_renderData.Add(new RenderData
        {
            mesh = projectileMesh,
            material = DataBase.m_projectileMeshMaterial
        });
        FactoryEntities.instance.m_renderDataIndices.Add(new RenderDataIndex { Value = 2 });

        /* For:
         * Player body
         */
        SystemSpritesRenderer.m_renderData.Add(new RenderData
        {
            mesh = centeredMesh,
            material = DataBase.m_playerBodyMaterial
        });
        FactoryEntities.instance.m_renderDataIndices.Add(new RenderDataIndex { Value = 3 });

        /* For:
         * Cursor
         */
        SystemSpritesRenderer.m_renderData.Add(new RenderData
        {
            mesh = centeredMesh,
            material = DataBase.m_cursorMaterial
        });
        FactoryEntities.instance.m_renderDataIndices.Add(new RenderDataIndex { Value = 4 });
    }

    //Set sprites buffer for all animations used in the game
    void SetAnimationSprites()
    {
        m_projectilesSettings.Clear();
        m_explosionSettings.Clear();
        m_animationIndices.Clear();

        //We need to know in which animation sprite index we are adding
        //So we can know with sprite in FactorySpriteSheets.m_animationSprites
        //correspond to which animation
        m_currentSpriteIndex = 0;

        //Player has two animation
        AddAnimation(DataBase.m_player.bodyAnimation);
        AddAnimation(DataBase.m_player.legsAnimation);

        //Count projectile animations of player
        for (int i = 0; i < DataBase.m_player.guns.Length; i++)
        {
            if (m_projectilesSettings.IndexOf(DataBase.m_player.guns[i].projectile) == -1)
            {
                m_projectilesSettings.Add(DataBase.m_player.guns[i].projectile);
                AddAnimation(DataBase.m_player.guns[i].projectile.animation);
                if (m_explosionSettings.IndexOf(DataBase.m_player.guns[i].projectile.explosion) == -1)
                {
                    m_explosionSettings.Add(DataBase.m_player.guns[i].projectile.explosion);
                    AnimationData animationData = AddAnimation(DataBase.m_player.guns[i].projectile.explosion.animation);
                }
                WeaponController.instance.m_weaponShotClips.Add(DataBase.m_player.guns[i].projectile.soundFX);
            }
        }

        //Each state of each simple NPC has one animation
        for (int i = 0; i < DataBase.m_hordes.Length; i++)
        {
            Horde horde = DataBase.m_hordes[i];
            for (int j = 0; j < horde.collectableSpawns.Length; j++)
            {
                if (m_collectableSettings.IndexOf(horde.collectableSpawns[j].settings) == -1)
                {
                    m_collectableSettings.Add(horde.collectableSpawns[j].settings);
                }
            }

            for (int j = 0; j < horde.waves.Length; j++)
            {
                SimpleNPCsettings simpleNPCsettings = horde.waves[j].simpleNPC;
                if (simpleNPCsettings != null)
                {
                    if (m_simpleNpcSettingsList.IndexOf(simpleNPCsettings) == -1)
                    {
                        m_simpleNpcSettingsList.Add(simpleNPCsettings);
                        AddAnimation(simpleNPCsettings.animation);
                    }
                }
                else
                {
                    NPCsettings npcSettings = horde.waves[j].NPC;
                    if (m_npcSettingsList.IndexOf(npcSettings) == -1)
                    {
                        AddAnimation(npcSettings.shadow);
                        m_npcSettingsList.Add(npcSettings);
                        for (int k = 0; k < npcSettings.projectiles.Length; k++)
                        {
                            ProjectileProb projectileProb = npcSettings.projectiles[k];
                            SeekerProjectileSettings seekerProjectileSettings = projectileProb.projectile as SeekerProjectileSettings;
                            if (seekerProjectileSettings == null)
                            {
                                if (m_projectilesSettings.IndexOf(projectileProb.projectile) == -1)
                                {
                                    m_projectilesSettings.Add(projectileProb.projectile);
                                    AddAnimation(projectileProb.projectile.animation);

                                    if (m_explosionSettings.IndexOf(projectileProb.projectile.explosion) == -1)
                                    {
                                        m_explosionSettings.Add(projectileProb.projectile.explosion);
                                        //AddAnimation(projectileProb.projectile.animation);
                                    }
                                }
                            }
                            else if (m_seekerProjectilesSettings.IndexOf(seekerProjectileSettings) == -1)
                            {
                                m_seekerProjectilesSettings.Add(seekerProjectileSettings);
                                AddAnimation(seekerProjectileSettings.animation);

                                if (m_explosionSettings.IndexOf(seekerProjectileSettings.explosion) == -1)
                                {
                                    m_explosionSettings.Add(seekerProjectileSettings.explosion);
                                    //AddAnimation(projectileProb.projectile.animation);
                                }
                            }
                        }

                        for (int k = 0; k < npcSettings.states.Length; k++)
                        {
                            AddAnimation(npcSettings.states[k].animation);
                        }
                    }
                }
            }
        }
    }

    void InitCreationalTemplate()
    {
        CreationalTemplates.m_explosions = new TemplateExplosion[m_explosionSettings.Count];
        CreationalTemplates.m_projectiles = new TemplateProjectile[m_projectilesSettings.Count];
        CreationalTemplates.m_seekerProjectiles = new TemplateSeekerProjectile[m_seekerProjectilesSettings.Count];
        CreationalTemplates.m_NPCs = new NativeArray<TemplateNPC>(m_npcSettingsList.Count, Allocator.Persistent);
        CreationalTemplates.m_simpleNPCs = new NativeArray<TemplateSimpleNPC>(m_simpleNpcSettingsList.Count, Allocator.Persistent);
        CreationalTemplates.m_collidables = new NativeArray<TemplateEnvironmentalCollidable>(DataBase.m_CollidableSettings.Length,Allocator.Persistent);
        CreationalTemplates.m_noncollidable = new TemplateEnvironmentalNonCollidable[DataBase.m_NonCollidableSettings.Length];
        /*
        CreationalTemplates.m_collectables_projectile = new TemplateEnvironmentalCollectable[DataBase.m_CollectableSettings_projectiles.Length];
        CreationalTemplates.m_collectables_life = new TemplateEnvironmentalCollectable[DataBase.m_CollectableSettings_life.Length];
        CreationalTemplates.m_collectables_speed = new TemplateEnvironmentalCollectable[DataBase.m_CollectableSettings_speed.Length];
        CreationalTemplates.m_collectables_invensibility = new TemplateEnvironmentalCollectable[DataBase.m_CollectableSettings_invensibility.Length];
        */
        CreationalTemplates.m_collectables = new NativeArray<TemplateEnvironmentalCollectable>(m_collectableSettings.Count,Allocator.Persistent);
        CreationalTemplates.m_hordes = new TemplateHorde[DataBase.m_hordes.Length];
        CreationalTemplates.m_guns = new TemplateGun[DataBase.m_player.guns.Length];
        JSystemNPC.m_npcShootOffsetY = new NativeArray<float>(m_npcSettingsList.Count, Allocator.Persistent);
    }

    void SetTemplates()
    {
        for (int i = 0; i < m_explosionSettings.Count; i++)
        {
            CreationalTemplates.m_explosions[i] = GetExplosion(m_explosionSettings[i]);
        }

        for (int i = 0; i < m_projectilesSettings.Count; i++)
        {
            CreationalTemplates.m_projectiles[i] = GetProjectile(m_projectilesSettings[i]);
        }

        for (int i = 0; i < m_seekerProjectilesSettings.Count; i++)
        {
            CreationalTemplates.m_seekerProjectiles[i] = GetSeekerProjectile(m_seekerProjectilesSettings[i]);
        }

        for (int i = 0; i < m_simpleNpcSettingsList.Count; i++)
        {
            CreationalTemplates.m_simpleNPCs[i] = GetSimpleNPC(m_simpleNpcSettingsList[i]);
        }

        for (int i = 0; i < m_npcSettingsList.Count; i++)
        {
            CreationalTemplates.m_NPCs[i] = GetNPC(m_npcSettingsList[i], i);
        }
        JSystemNPC.m_npcStateAnimationData = new NativeArray<StateAnimationData>(m_npcStateAnimationData.ToArray(), Allocator.Persistent);
        

        for (int i = 0; i < DataBase.m_CollidableSettings.Length; i++)
        {
            CreationalTemplates.m_collidables[i] = GetCollidable(DataBase.m_CollidableSettings[i]);
        }

        for (int i = 0; i < m_collectableSettings.Count; i++)
        {
            CreationalTemplates.m_collectables[i] = GetCollectable(i, m_collectableSettings[i]);
        }

        for (int i = 0; i < DataBase.m_hordes.Length; i++)
        {
            Horde horde = DataBase.m_hordes[i];
            TemplateHorde templateHorde = new TemplateHorde();
            templateHorde.waves = new TemplateHordeWave[horde.waves.Length];
            for (int j = 0; j < horde.waves.Length; j++)
            {
                templateHorde.waves[j] = GetHordeWave(horde.waves[j]);
            }
            templateHorde.timeLength = horde.TimeLength;
            templateHorde.icon = horde.icon;

            templateHorde.collectableSpawns = new CollectableSpawn[horde.collectableSpawns.Length];
            for (int j = 0; j < horde.collectableSpawns.Length; j++)
            {
                templateHorde.collectableSpawns[j] = new CollectableSpawn {
                    collectableIndex = m_collectableSettings.IndexOf(DataBase.m_hordes[i].collectableSpawns[j].settings),
                    amount = horde.collectableSpawns[j].amount
                };
            }
            CreationalTemplates.m_hordes[i] = templateHorde;
        }

        CreationalTemplates.m_player = GetPlayer();
        for (int i = 0; i < DataBase.m_player.guns.Length; i++)
        {
            CreationalTemplates.m_guns[i] = GetGun(DataBase.m_player.guns[i]);
        }

        int count = 0;
        foreach (KeyValuePair<int, List<NPCprojectileData>> vk in m_npcProjectiles)
        {
            count += vk.Value.Count;
        }
        JSystemNPC.m_npcProjectiles = new NativeMultiHashMap<int, NPCprojectileData>(count, Allocator.Persistent);

        foreach (KeyValuePair<int, List<NPCprojectileData>> vk in m_npcProjectiles)
        {
            //Descendent because m_npcProjectiles (MultiHashMap) adds at the beginning
            for (int i = vk.Value.Count - 1; i > -1; i--)
            {
                JSystemNPC.m_npcProjectiles.Add(vk.Key, vk.Value[i]);
            }
        }

        CreationalTemplates.m_gameCursor = GetGameCursor();
    }

    #region Templates
    TemplateExplosion GetExplosion(ExplosionSettings settings)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.animation.sprites[0]) * settings.scale;
        AnimationData animationData = AddAnimation(settings.animation);
        TemplateExplosion template = new TemplateExplosion
        {
            renderDataIndex = 1,
            lifeTime = animationData.frameDuration * animationData.framesCount,
            scale = new NonUniformScale { Value = spriteToWorldScale },
            destructionData = new DestructionData { Value = new int4(0, 0, -1, 0) },
            animation = animationData,
            initialAnimationFrame = m_temp_animationSprites[animationData.animationIndex],
            pivote = new float3(0, -spriteToWorldScale.y * 0.5f, -spriteToWorldScale.y * 0.5f * GameGlobals.instance.m_positionYmultiplier),
            aundioIndex = AudioManager.instance.AddSound(settings.soundFX)
        };
        return template;
    }

    TemplateProjectile GetProjectile(ProjectileSettings settings)
    {
        AnimationData animationData = AddAnimation(settings.animation);
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.animation.sprites[0]) * settings.scale;

        int aundioIndex = -1;
        if (settings.addToAudioManager)
        {
            aundioIndex = AudioManager.instance.AddSound(settings.soundFX);
        }
        TemplateProjectile template = new TemplateProjectile
        {
            renderDataIndex = 2,
            speed = settings.speed * m_difficultyLevel.enemySpeed,
            lifeTime = settings.lifeTime,
            life = new Life { Value = settings.life * m_difficultyLevel.enemyLife },
            damage = new Damage { Value = settings.damage * m_difficultyLevel.enemyDamage },
            circleCollider = new CircleCollider { Value = settings.circleCollider },
            scale = new NonUniformScale { Value = spriteToWorldScale },
            destructionData = new int2(0, m_explosionSettings.IndexOf(settings.explosion)),
            animation = animationData,
            initialAnimationFrame = m_temp_animationSprites[animationData.animationIndex],
            aundioIndex = aundioIndex
        };
        return template;
    }

    TemplateSeekerProjectile GetSeekerProjectile(SeekerProjectileSettings settings)
    {
        AnimationData animationData = AddAnimation(settings.animation);
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.animation.sprites[0]) * settings.scale;

        TemplateSeekerProjectile template = new TemplateSeekerProjectile
        {
            renderDataIndex = 2,
            lifeTime = settings.lifeTime * m_difficultyLevel.playerSpeed,
            life = new Life { Value = settings.life },
            damage = new Damage { Value = settings.damage },
            circleCollider = new CircleCollider { Value = settings.circleCollider },
            scale = new NonUniformScale { Value = spriteToWorldScale },
            destructionData = new int2(0, m_explosionSettings.IndexOf(settings.explosion)),
            animation = animationData,
            initialAnimationFrame = m_temp_animationSprites[animationData.animationIndex],
            aundioIndex = AudioManager.instance.AddSound(settings.soundFX),
            maxForceMin = settings.maxForceMin * m_difficultyLevel.enemySpeed,
            maxForceMax = settings.maxForceMax * m_difficultyLevel.enemySpeed,
            maxSpeedMin = settings.maxSpeedMin * m_difficultyLevel.enemySpeed,
            maxSpeedMax = settings.maxSpeedMax * m_difficultyLevel.enemySpeed
        };
        return template;
    }

    TemplatePlayer GetPlayer()
    {
        WeaponController.instance.m_projectilesSettings = new WeaponSetting[DataBase.m_player.guns.Length];
        for (int i = 0; i < DataBase.m_player.guns.Length; i++)
        {
            WeaponController.instance.m_projectilesSettings[i] = new WeaponSetting
            {
                icon = DataBase.m_player.guns[i].projectile.icon,
                audioIndex = CreationalTemplates.m_projectiles[m_projectilesSettings.IndexOf(DataBase.m_player.guns[i].projectile)].aundioIndex,
                cooldown = DataBase.m_player.guns[i].projectile.cooldown
            };
        }

        WeaponController.instance.m_gunVerticalAnimation = DataBase.m_player.gunVerticalAnimation;

        AnimationData legsAnimationData = AddAnimation(DataBase.m_player.legsAnimation);
        AnimationData bodyAnimationData = AddAnimation(DataBase.m_player.bodyAnimation);
        float3 legsSpriteToWorldScale = GetSpriteWorldSize(DataBase.m_player.legsAnimation.sprites[0]) * DataBase.m_player.scale;
        legsSpriteToWorldScale.z = 1;
        float3 bodySpriteToWorldScale = GetSpriteWorldSize(DataBase.m_player.bodyAnimation.sprites[0]) * DataBase.m_player.scale;
        bodySpriteToWorldScale.z = 1;
        float3 bodyLocalPosition = new float3(DataBase.m_player.bodyLocalPosition.x, DataBase.m_player.bodyLocalPosition.y, DataBase.m_player.bodyLocalPosition.z * GameGlobals.instance.m_positionYmultiplier);

        AnimationData shadowAnimationData = AddAnimation(DataBase.m_player.shadow);
        float3 shadowSpriteToWorldScale = GetSpriteWorldSize(DataBase.m_player.shadow.sprites[0]) * DataBase.m_player.scale;
        shadowSpriteToWorldScale *= new float3(DataBase.m_player.shadowScale, 0);
        return new TemplatePlayer
        {
            bodyRenderDataIndex = 3,
            legsRenderDataIndex = 1,
            vehicleLimits = new VehicleLimits {
                maxForce = DataBase.m_player.force * m_difficultyLevel.playerSpeed,
                maxSpeed = DataBase.m_player.speed * m_difficultyLevel.playerSpeed
            },
            separationData = new SeparationData {
                intrinsicSeparationWeight = 1.5f,
                separationGroup = DataBase.m_player.separationGroup,
                separationGroups = DataBase.m_player.separationGroups
            },
            life = new Life { Value = DataBase.m_player.life },
            bodyScale = new NonUniformScale { Value = bodySpriteToWorldScale },
            legsScale = new NonUniformScale { Value = legsSpriteToWorldScale },
            destructionData = new DestructionData { Value = new int4(1, 2, -1, 0) },
            bodyAnimation = bodyAnimationData,
            legsAnimation = legsAnimationData,
            bodyLocalPosition = bodyLocalPosition,
            bodyInitialAnimationFrame = m_temp_animationSprites[bodyAnimationData.animationIndex],
            legsInitialAnimationFrame = m_temp_animationSprites[legsAnimationData.animationIndex],
            rectCollider = new RectCollider {
                Value = new float4(-bodySpriteToWorldScale.x * 0.5f, 0, 
                        bodySpriteToWorldScale.x * 0.5f, bodySpriteToWorldScale.y + bodySpriteToWorldScale.y * 0.5f)
            },
            separationRadius = new SeparationRadius { Value = legsSpriteToWorldScale.x * DataBase.m_player.separationRadius },

            shadowAnimationData = shadowAnimationData,
            shadowInitialAnimationFrame = m_temp_animationSprites[shadowAnimationData.animationIndex],
            shadowScale = new NonUniformScale { Value = shadowSpriteToWorldScale },
            shadowOffset = DataBase.m_player.shadowOffset
        };
    }

    TemplateSimpleNPC GetSimpleNPC(SimpleNPCsettings settings)
    {
        AnimationData animationData = AddAnimation(settings.animation);
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.animation.sprites[0]) * settings.scale;

        AnimationData shadowAnimationData = AddAnimation(settings.shadow);
        float3 shadowSpriteToWorldScale = GetSpriteWorldSize(settings.shadow.sprites[0]) * settings.scale;
        shadowSpriteToWorldScale *= new float3(settings.shadowScale, 0);

        TemplateSimpleNPC template = new TemplateSimpleNPC
        {
            renderDataIndex = 1,
            templateIndex = new TemplateIndex { Value = m_simpleNpcSettingsList.IndexOf(settings) },
            maxForceMin = settings.maxForceMin * m_difficultyLevel.enemySpeed,
            maxForceMax = settings.maxForceMax * m_difficultyLevel.enemySpeed,
            maxSpeedMin = settings.maxSpeedMin * m_difficultyLevel.enemySpeed,
            maxSpeedMax = settings.maxSpeedMax * m_difficultyLevel.enemySpeed,
            separationData = new SeparationData
            {
                intrinsicSeparationWeight = settings.intrinsicSeparationWeight,
                intrinsicAvoidanceWeight = settings.intrinsicAvoidanceWeight,
                separationGroup = settings.separationGroup,
                separationGroups = settings.separationGroups
            },
            life = new Life { Value = settings.life * m_difficultyLevel.enemyLife },
            damage = new Damage { Value = settings.damage * m_difficultyLevel.enemyDamage },
            scale = new NonUniformScale { Value = spriteToWorldScale },
            destructionData = new DestructionData { Value = new int4(2, 0, -1, 1) },
            animation = animationData,
            initialAnimationFrame = m_temp_animationSprites[animationData.animationIndex],
            rectCollider = new RectCollider { Value = new float4(-spriteToWorldScale.x * 0.5f * settings.collisionScale.x, 0, 
            spriteToWorldScale.x * 0.5f * settings.collisionScale.x, spriteToWorldScale.y * settings.collisionScale.y) },
            separationRadius = new SeparationRadius { Value = spriteToWorldScale.x * settings.separationRadius },
            shadowAnimationData = shadowAnimationData,
            shadowInitialAnimationFrame = m_temp_animationSprites[shadowAnimationData.animationIndex],
            shadowScale = new NonUniformScale { Value = shadowSpriteToWorldScale },
            shadowOffset = settings.shadowOffset
        };

        return template;
    }

    TemplateNPC GetNPC(NPCsettings settings, int index)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.states[0].animation.sprites[0]) * settings.scale;

        AnimationData shadowAnimationData = AddAnimation(settings.shadow);
        float3 shadowSpriteToWorldScale = GetSpriteWorldSize(settings.shadow.sprites[0]) * settings.scale;
        shadowSpriteToWorldScale *= new float3(settings.shadowScale, 0);

        TemplateNPC template = new TemplateNPC
        {
            renderDataIndex = 1,
            maxForceMin = settings.maxForceMin * m_difficultyLevel.enemySpeed,
            maxForceMax = settings.maxForceMax * m_difficultyLevel.enemySpeed,
            maxSpeedMin = settings.maxSpeedMin * m_difficultyLevel.enemySpeed,
            maxSpeedMax = settings.maxSpeedMax * m_difficultyLevel.enemySpeed,
            separationData = new SeparationData
            {
                intrinsicSeparationWeight = settings.intrinsicSeparationWeight,
                intrinsicAvoidanceWeight = settings.intrinsicAvoidanceWeight,
                separationGroup = settings.separationGroup,
                separationGroups = settings.separationGroups
            },
            life = new Life { Value = settings.life * m_difficultyLevel.enemyLife },
            damage = new Damage { Value = settings.damage * m_difficultyLevel.enemyDamage },
            scale = new NonUniformScale { Value = spriteToWorldScale },
            destructionData = new DestructionData { Value = new int4(2, 1, -1, 1) },
            state = new NPCstate {
                NPCindex = index,
                Value = (int)NPC_STATE.idle,
                stopOnIdle = settings.stopOnIdle
            },
            rectCollider = new RectCollider { Value = new float4(-spriteToWorldScale.x * 0.5f * settings.collisionScale.x, 0,
            spriteToWorldScale.x * 0.5f * settings.collisionScale.x, spriteToWorldScale.y * settings.collisionScale.y) },
            separationRadius = new SeparationRadius { Value = spriteToWorldScale.x * settings.separationRadius },
            shadowAnimationData = shadowAnimationData,
            shadowInitialAnimationFrame = m_temp_animationSprites[shadowAnimationData.animationIndex],
            shadowScale = new NonUniformScale { Value = shadowSpriteToWorldScale },
            shadowOffset = settings.shadowOffset
        };

        JSystemNPC.m_npcShootOffsetY[m_npcSettingsList.IndexOf(settings)] = settings.shootOffsetY * spriteToWorldScale.y * settings.collisionScale.y;


        for (int i = 0; i < settings.states.Length; i++)
        {
            NPCstateData data = settings.states[i];
            AnimationData animation = AddAnimation(data.animation);
            float duration = 0;
            if (data.duration == -1)
            {
                duration = data.animation.sprites.Length * animation.frameDuration;
            }
            else if (data.duration >= 0)
            {
                duration = data.duration;
            }
            m_npcStateAnimationData.Add(
                new StateAnimationData
                {
                    animationIndex = animation.animationIndex,
                    framesCount = animation.framesCount,
                    frameDuration = animation.frameDuration,
                    duration = duration
                });
        }

        AddNPCprojectile(settings);

        //Set state to walk:
        template.initialAnimationFrame = m_temp_animationSprites[m_npcStateAnimationData[index * GameGlobals.NPCstates + (int)NPC_STATE.walk].animationIndex];
        return template;
    }

    TemplateEnvironmentalCollidable GetCollidable(CollidableSettings settings)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.sprite) * settings.scale;
        TemplateEnvironmentalCollidable template = new TemplateEnvironmentalCollidable
        {
            renderDataIndex = 1,
            life = settings.life,
            separationRadius = spriteToWorldScale.x * settings.widthColliderScale * 0.5f,
            scale = spriteToWorldScale,
            destructionData = new int4(3, -1, -1, 0),
            sprite = GetUVspriteRect(settings.sprite.rect, settings.sprite.texture),
            rectCollider = new float4(-spriteToWorldScale.x * 0.5f * settings.widthColliderScale, 0.1f,
                spriteToWorldScale.x * 0.5f * settings.widthColliderScale, spriteToWorldScale.y)
        };
        return template;
    }

    TemplateEnvironmentalNonCollidable GetNonCollidable(StaticObjectRenderSettings settings)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.sprite) * settings.scale;
        TemplateEnvironmentalNonCollidable template = new TemplateEnvironmentalNonCollidable
        {
            renderDataIndex = 1,
            scale = new NonUniformScale { Value = spriteToWorldScale },
            sprite = GetUVspriteRect(settings.sprite.rect, settings.sprite.texture)
        };
        return template;

    }

    TemplateEnvironmentalCollectable GetCollectable(int index, CollectableSettings settings)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.sprite) * settings.scale;
        TemplateEnvironmentalCollectable template = new TemplateEnvironmentalCollectable
        {
            type = settings.type,
            renderDataIndex = 1,
            collectable = new Collectable {
                index = index,
                type = settings.type,
                amount = (int)settings.amount
            },
            scale = new NonUniformScale { Value = spriteToWorldScale },
            sprite = GetUVspriteRect(settings.sprite.rect, settings.sprite.texture),
            aundioIndex = AudioManager.instance.AddSound(settings.soundFX)
        };
        return template;
    }

    TemplateGun GetGun(GunSettings settings)
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(settings.sprite) * settings.scale;
        TemplateGun template = new TemplateGun
        {
            renderDataIndex = 1,
            scale = new NonUniformScale { Value = spriteToWorldScale },
            sprite = GetUVspriteRect(settings.sprite.rect, settings.sprite.texture),
            localPosition = new float3(settings.localPosition.x, settings.localPosition.y, settings.localPosition.z * GameGlobals.instance.m_positionYmultiplier),
            projectileLocalOrigin = settings.projectileLocalOrigin
        };
        return template;
    }

    TemplateEnvironmentalNonCollidable GetGameCursor()
    {
        float3 spriteToWorldScale = GetSpriteWorldSize(DataBase.m_circleSprite);
        TemplateEnvironmentalNonCollidable template = new TemplateEnvironmentalNonCollidable
        {
            renderDataIndex = 4,
            scale = new NonUniformScale { Value = new float3(spriteToWorldScale.x * DataBase.m_circleScale, spriteToWorldScale.y * DataBase.m_circleScale, 1) },
            sprite = GetUVspriteRect(DataBase.m_circleSprite.rect, DataBase.m_circleSprite.texture)
        };
        return template;
    }

    TemplateHordeWave GetHordeWave(HordeWave settings)
    {
        TemplateHordeWave template = new TemplateHordeWave
        {
            simpleNPC = settings.simpleNPC != null ? m_simpleNpcSettingsList.IndexOf(settings.simpleNPC) : -1,
            NPC = settings.NPC != null ? m_npcSettingsList.IndexOf(settings.NPC) : -1,
            spawnTimeDelay = settings.spawnTimeDelay,
            cameraMargin = settings.cameraMargin,
            amount = settings.amount,
            direction = settings.direction,
            unitDensity = settings.unitDensity
        };
        return template;
    }

    #endregion

    #region Utils

    AnimationData AddAnimation(SpriteAnimation spriteAnimation)
    {
        if (!m_animationIndices.ContainsKey(spriteAnimation))
        {
            Rect spriteRect;
            Sprite[] sprites = spriteAnimation.sprites;
            Texture2D texture = sprites[0].texture;
            int animationIndex = m_currentSpriteIndex;
            for (int j = 0; j<sprites.Length; j++)
            {
                spriteRect = sprites[j].rect;
                m_temp_animationSprites.Add(GetUVspriteRect(spriteRect, texture));
                m_currentSpriteIndex++;
            }
            AnimationData animation = new AnimationData {
                animationIndex = animationIndex,
                framesCount = m_currentSpriteIndex - animationIndex,
                frameDuration = spriteAnimation.frameDuration
            };
            m_animationIndices.Add(spriteAnimation, animation);
            return animation;
        }
        else
        {
            return m_animationIndices[spriteAnimation];
        }
    }

    void AddNPCprojectile(NPCsettings npcSettings)
    {
        int index = m_npcSettingsList.IndexOf(npcSettings);
        if(!m_npcProjectiles.ContainsKey(index))
        {
            m_npcProjectiles.Add(index, new List<NPCprojectileData>());
        }
        List<NPCprojectileData> projectiles = m_npcProjectiles[index];
        for (int i = 0; i < npcSettings.projectiles.Length; i++)
        {
            ProjectileProb projectileProb = npcSettings.projectiles[i];
            float distance2 = projectileProb.shotDistance > 0 ? projectileProb.shotDistance * projectileProb.shotDistance:
                    (projectileProb.projectile.lifeTime * 0.8f * projectileProb.projectile.speed) * 
                    (projectileProb.projectile.lifeTime * 0.8f * projectileProb.projectile.speed);
            bool isSeeker = (projectileProb.projectile as SeekerProjectileSettings) != null;
            projectiles.Add(new NPCprojectileData
            {
                projectileIndex = isSeeker? m_seekerProjectilesSettings.IndexOf((SeekerProjectileSettings)projectileProb.projectile) : m_projectilesSettings.IndexOf(projectileProb.projectile),
                shotDistance2 = distance2,
                probability = projectileProb.probability,
                isSeeker = isSeeker
            });
        }
    }

    public Mesh GetQuad(Vector3 bottomLeft, Vector3 topLeft, Vector3 topRight, Vector3 bottomRight)
    {
        Vector3[] vertices = new Vector3[4] { bottomLeft, topLeft, topRight, bottomRight };
        Vector2[] uv = new Vector2[4];
        int[] triangles = new int[6];

        uv[0] = new Vector2(0, 0);
        uv[1] = new Vector2(0, 1);
        uv[2] = new Vector2(1, 1);
        uv[3] = new Vector2(1, 0);

        triangles[0] = 0;
        triangles[1] = 1;
        triangles[2] = 3;
        triangles[3] = 1;
        triangles[4] = 2;
        triangles[5] = 3;

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        return mesh;
    }

    float3 GetSpriteWorldSize(Sprite sprite)
    {
        float3 scale = new float3(sprite.rect.width / sprite.pixelsPerUnit,
                sprite.rect.height / sprite.pixelsPerUnit, 1);
        return scale;
    }

    float2 TextureToWorld(Vector2 v, float pixelsPerUnit)
    {
        return new float2(v.x / pixelsPerUnit, v.y / pixelsPerUnit);
    }

    public static float4 GetUVspriteRect(Rect spriteRect, Texture2D texture)
    {
        return new float4(
            spriteRect.width / texture.width,
            spriteRect.height / texture.height,
            spriteRect.x / texture.width,
            spriteRect.y / texture.height
        );
    }
    #endregion
}
