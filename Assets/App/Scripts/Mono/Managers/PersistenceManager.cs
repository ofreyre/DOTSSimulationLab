using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

//Place this script before AudioManager
public class PersistenceManager : MonoBehaviour,IInitiable, IInstantiable
{
    public static PersistenceManager instance;

    public string RELATIVE_GAME = "game";
    public string RELATIVE_TOTALITEMS = "game/totalItems";
    public string RELATIVE_TERRAIN = "game/terrain";
    public string RELATIVE_COLLIDABLE = "game/collidable";
    public string RELATIVE_COLLECTABLE = "game/collectable";
    public string RELATIVE_SIMPLE_NPC = "game/simpleNPCs";
    public string RELATIVE_NPC = "game/NPCs";
    public string RELATIVE_PLAYER = "game/player";

    //This path should be outside the game path or will be deleted each time the player saves the game.
    public string RELATIVE_SETTINGS = "settings";

    bool m_isProcessing;
    int m_itemsProcessed;

    PersistentItemCounts m_persistentItemCounts;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        if(!UtilsFileIO.FolderExist(RELATIVE_GAME))
        {
            UtilsFileIO.CreateFolder(RELATIVE_GAME);
        }

        if(!UtilsFileIO.FileExist(RELATIVE_SETTINGS))
        {
            UtilsFileIO.Save(new PersistentSettings { 
                volume = 1,
                showInstructions = true
            }, 
            RELATIVE_SETTINGS);
        }
    }

    public void CleanGame()
    {
        UtilsFileIO.DeleteFolder(RELATIVE_GAME);
        UtilsFileIO.CreateFolder(RELATIVE_GAME);
        m_persistentItemCounts = new PersistentItemCounts();
    }

    public void SaveTerrain(List<Position_Index> list)
    {
        SaveTerrain(list.ToArray());
    }

    public void SaveTerrain(Position_Index[] array)
    {
        UtilsFileIO.Save(new ArrayPosition_Index { value = array }, RELATIVE_TERRAIN);
        m_persistentItemCounts.terrain = array.Length;
    }

    public void SaveCollidables(List<Position_Index_amount> list)
    {
        SaveCollidables(list.ToArray());
    }

    public void SaveCollidables(Position_Index_amount[] array)
    {
        UtilsFileIO.Save(new ArrayPosition_Index_amount { value = array }, RELATIVE_COLLIDABLE);
        m_persistentItemCounts.collidable = array.Length;
        UtilsFileIO.Save(m_persistentItemCounts, RELATIVE_TOTALITEMS);
    }

    public int SaveItemsCount
    {
        get
        {
            return 1 + //for player
                UtilsFileIO.Load<PersistentItemCounts>(RELATIVE_TOTALITEMS).collidable + 
                SystemSaveGame.instance.CollectablesCount +
                SystemSaveGame.instance.SimpleNPCsCount +
                SystemSaveGame.instance.NPCsCount;
        }
    }

    IEnumerator SaveCollidables()
    {
        m_isProcessing = true;

        ArrayPosition_Index_amount arrayContainer = UtilsFileIO.Load<ArrayPosition_Index_amount>(RELATIVE_COLLIDABLE);
        Position_Index_amount[] collidablesSaved = arrayContainer.value;

        NativeArray<int> collidablesKeys = JSystemSpatialPartition.m_spacialPartitionDamageStatic.GetKeyArray(Allocator.Persistent);

        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        List<Position_Index_amount> list = new List<Position_Index_amount>();
        m_persistentItemCounts.collidable = 0;
        for (int i = 0; i < collidablesSaved.Length; i++)
        {
            Position_Index_amount data = collidablesSaved[i];
            int key = (int)data.position.x + (int)data.position.y * spatialPartitionMultiplierY;
            if (collidablesKeys.Contains(key))
            {
                list.Add(new Position_Index_amount {
                    position = data.position,
                    index = data.index,
                    amount = JSystemSpatialPartition.m_spacialPartitionDamageStatic[key].life
                });
            }

            m_persistentItemCounts.collidable++;
            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        collidablesKeys.Dispose();
        ArrayPosition_Index_amount array = new ArrayPosition_Index_amount
        {
            value = list.ToArray()
        };
        UtilsFileIO.Save(array, RELATIVE_COLLIDABLE);
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    IEnumerator SaveCollectables()
    {
        m_isProcessing = true;
        NativeArray<Entity> entities = SystemSaveGame.instance.Collectables;
        List<Position_Index> persistentData = new List<Position_Index>();

        m_persistentItemCounts.collectables = 0;
        for (int i = 0; i < entities.Length; i++)
        {
            Entity entity = entities[i];
            persistentData.Add(new Position_Index
            {
                position = GameGlobals.EntityManager.GetComponentData<Translation>(entity).Value,
                index = GameGlobals.EntityManager.GetComponentData<Collectable>(entity).index
            });

            m_persistentItemCounts.collectables++;
            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        entities.Dispose();
        UtilsFileIO.Save(new ArrayPosition_Index { value = persistentData.ToArray() }, RELATIVE_COLLECTABLE);
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    IEnumerator SaveSimpleNPCs()
    {
        m_isProcessing = true;
        NativeArray<Entity> entities = SystemSaveGame.instance.SimpleNPCs;
        List<Position_Index_amount> persistentData = new List<Position_Index_amount>();

        m_persistentItemCounts.simpleNPCs = 0;
        for (int i = 0; i < entities.Length; i++)
        {
            Entity entity = entities[i];
            persistentData.Add(new Position_Index_amount
            {
                position = GameGlobals.EntityManager.GetComponentData<Translation>(entity).Value,
                index = GameGlobals.EntityManager.GetComponentData<TemplateIndex>(entity).Value,
                amount = GameGlobals.EntityManager.GetComponentData<Life>(entity).Value
            });

            m_persistentItemCounts.simpleNPCs++;
            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        entities.Dispose();
        UtilsFileIO.Save(new ArrayPosition_Index_amount { value = persistentData.ToArray() }, RELATIVE_SIMPLE_NPC);
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    IEnumerator SaveNPCs()
    {
        m_isProcessing = true;
        NativeArray<Entity> entities = SystemSaveGame.instance.NPCs;
        List<Position_Index_amount> persistentData = new List<Position_Index_amount>();

        m_persistentItemCounts.NPCs = 0;
        for (int i = 0; i < entities.Length; i++)
        {
            Entity entity = entities[i];
            persistentData.Add(new Position_Index_amount
            {
                position = GameGlobals.EntityManager.GetComponentData<Translation>(entity).Value,
                index = GameGlobals.EntityManager.GetComponentData<NPCstate>(entity).NPCindex,
                amount = GameGlobals.EntityManager.GetComponentData<Life>(entity).Value
            });

            m_persistentItemCounts.NPCs++;
            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        entities.Dispose();
        UtilsFileIO.Save(new ArrayPosition_Index_amount { value = persistentData.ToArray() }, RELATIVE_NPC);
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    void SavePlayer()
    {
        VehicleLimits limits = GameGlobals.EntityManager.GetComponentData<VehicleLimits>(GameGlobals.Player);
        PersistentPlayer player = new PersistentPlayer
        {
            difficulty = EditionToRuntimeData.DifficultyLevel,
            position = GameGlobals.PlayerPosition,
            life = PlayerLifeController.instance.Value,
            lifeMax = PlayerLifeController.instance.MaxValue,
            weapon = WeaponController.instance.Weapon,
            projectiles = WeaponController.instance.ProjectilesAmount,
            maxForce = limits.maxForce,
            maxSpeed = limits.maxSpeed,
            hordeIndex = GameState_Play.instance.m_hordeIndex,
            waveIndex = GameState_Play.instance.m_waveIndex,
            hordesTime = GameState_Play.instance.m_hordesTime,
            waveTime = GameState_Play.instance.m_waveTime
        };
        UtilsFileIO.Save(player, RELATIVE_PLAYER);
    }

    public bool GameFolderExist { get { return UtilsFileIO.FolderExist(RELATIVE_GAME); } }

    public bool SavedGameExist { get { return UtilsFileIO.FileExist(RELATIVE_PLAYER); } }

    public void Save()
    {
        StartCoroutine(_Save());
    }

    IEnumerator _Save()
    {
        m_persistentItemCounts = UtilsFileIO.Load<PersistentItemCounts>(RELATIVE_TOTALITEMS);
        m_itemsProcessed = 0;
        if (!GameFolderExist)
        {
            UtilsFileIO.CreateFolder(RELATIVE_GAME);
        }

        SavePlayer();

        StartCoroutine(SaveCollidables());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(SaveCollectables());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(SaveSimpleNPCs());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(SaveNPCs());
        yield return new WaitWhile(() => m_isProcessing);

        UtilsFileIO.Save(m_persistentItemCounts, RELATIVE_TOTALITEMS);

        EventManager.DispatchOnGameSaved();
    }

    public int LoadItemsCount
    {
        get
        {
            PersistentItemCounts persistentItemCounts = UtilsFileIO.Load<PersistentItemCounts>(RELATIVE_TOTALITEMS);
            return 1 + //for player
                persistentItemCounts.terrain +
                persistentItemCounts.collidable +
                persistentItemCounts.collectables +
                persistentItemCounts.simpleNPCs +
                persistentItemCounts.NPCs;
        }
    }

    public void Load()
    {
        StartCoroutine(_Load());
    }

    IEnumerator _Load()
    {
        m_itemsProcessed = 0;

        StartCoroutine(LoadTerrain());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(LoadCollidables());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(LoadCollectables());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(LoadSimpleNPCs());
        yield return new WaitWhile(() => m_isProcessing);

        StartCoroutine(LoadNPCs());
        yield return new WaitWhile(() => m_isProcessing);

        EventManager.DispatchOnFinish();
    }

    public PersistentPlayer LoadPlayer()
    {
        return UtilsFileIO.Load<PersistentPlayer>(RELATIVE_PLAYER);
    }

    public static Position_Index[] Terrain
    {
        get
        {
            return UtilsFileIO.Load<ArrayPosition_Index>(instance.RELATIVE_TERRAIN).value;
        }
    }

    IEnumerator LoadTerrain()
    {
        m_isProcessing = true;
        Position_Index[] terrain = UtilsFileIO.Load<ArrayPosition_Index>(RELATIVE_TERRAIN).value;
        Dictionary<int, Vector4> tileRects = TerrainGenerator.instance.TileRects;

        if (JSystemRenderTerrain.m_terrain.IsCreated)
        {
            JSystemRenderTerrain.m_terrain.Dispose();
        }
        JSystemRenderTerrain.m_terrain = new NativeHashMap<int, RenderTerrainData>(terrain.Length, Allocator.Persistent);

        for (int i = 0; i < terrain.Length; i++)
        {
            TerrainGenerator.instance.AddCollidable(tileRects, JSystemRenderTerrain.m_terrain, terrain[i]);

            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }

        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    public static Position_Index_amount[] Collidables
    {
        get
        {
            return UtilsFileIO.Load<ArrayPosition_Index_amount>(instance.RELATIVE_COLLIDABLE).value;
        }
    }

    IEnumerator LoadCollidables()
    {
        m_isProcessing = true;
        ArrayPosition_Index_amount arrayContainer = UtilsFileIO.Load<ArrayPosition_Index_amount>(RELATIVE_COLLIDABLE);
        Position_Index_amount[] collidables = arrayContainer.value;
        int spatialPartitionMultiplierY = GameGlobals.instance.m_spatialPartitionMultiplierY;
        if (JSystemSeparate.m_spatialPartitionSeparateStatic.IsCreated)
        {
            JSystemSeparate.m_spatialPartitionSeparateStatic.Dispose();
        }
        JSystemSeparate.m_spatialPartitionSeparateStatic = new NativeHashMap<int, SpatialSeparate>(collidables.Length, Allocator.Persistent);

        if (JSystemSpatialPartition.m_spacialPartitionDamageStatic.IsCreated)
        {
            JSystemSpatialPartition.m_spacialPartitionDamageStatic.Dispose();
        }
        JSystemSpatialPartition.m_spacialPartitionDamageStatic = new NativeHashMap<int, SpatialDamage>(collidables.Length, Allocator.Persistent);

        if (JSystemSpatialPartition.m_spatialPartitionRenderStatics.IsCreated)
        {
            JSystemSpatialPartition.m_spatialPartitionRenderStatics.Dispose();
        }
        JSystemSpatialPartition.m_spatialPartitionRenderStatics = new NativeHashMap<int, SpatialRender>(collidables.Length, Allocator.Persistent);

        for (int i = 0; i < collidables.Length; i++)
        {
            Position_Index_amount persistentData = collidables[i];

            int key = (int)persistentData.position.x + (int)persistentData.position.y * spatialPartitionMultiplierY;
            WoodsGenerator.instance.GenerateTree(key, persistentData.position, persistentData.index, persistentData.amount,
                JSystemSeparate.m_spatialPartitionSeparateStatic,
                JSystemSpatialPartition.m_spacialPartitionDamageStatic,
                JSystemSpatialPartition.m_spatialPartitionRenderStatics);

            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }

        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    public static Position_Index[] Collectables
    {
        get
        {
            return UtilsFileIO.Load<ArrayPosition_Index>(instance.RELATIVE_COLLECTABLE).value;
        }
    }

    IEnumerator LoadCollectables()
    {
        m_isProcessing = true;
        Position_Index[] collectables = Collectables;
        for (int i = 0; i < collectables.Length; i++)
        {
            Position_Index persistentData = collectables[i];
            FactoryEntities.instance.SpawnEnvironmentalCollectable(CreationalTemplates.m_collectables[persistentData.index], persistentData.position);

            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    public static Position_Index_amount[] SimpleNPCs
    {
        get
        {
            return UtilsFileIO.Load<ArrayPosition_Index_amount>(instance.RELATIVE_SIMPLE_NPC).value;
        }
    }

    IEnumerator LoadSimpleNPCs()
    {
        m_isProcessing = true;
        Position_Index_amount[] simpleNPCs = UtilsFileIO.Load<ArrayPosition_Index_amount>(RELATIVE_SIMPLE_NPC).value;
        for (int i = 0; i < simpleNPCs.Length; i++)
        {
            Position_Index_amount persistentData = simpleNPCs[i];
            FactoryEntities.instance.SpawnSimpleNPC(persistentData);

            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    public static Position_Index_amount[] NPCs
    {
        get
        {
            return UtilsFileIO.Load<ArrayPosition_Index_amount>(instance.RELATIVE_NPC).value;
        }
    }

    IEnumerator LoadNPCs()
    {
        m_isProcessing = true;
        Position_Index_amount[] NPCs = UtilsFileIO.Load<ArrayPosition_Index_amount>(RELATIVE_NPC).value;
        for (int i = 0; i < NPCs.Length; i++)
        {
            Position_Index_amount persistentData = NPCs[i];
            FactoryEntities.instance.SpawnNPC(persistentData);

            m_itemsProcessed++;
            if (i % 1000 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
                yield return null;
            }
        }
        EventManager.DispatchOnGenarationAmountChange(m_itemsProcessed);
        m_isProcessing = false;
    }

    public PersistentSettings Settings {
        get { return UtilsFileIO.Load<PersistentSettings>(RELATIVE_SETTINGS); }
        set { UtilsFileIO.Save(value, RELATIVE_SETTINGS); }
    }

    public float Volume {
        get { return UtilsFileIO.Load<PersistentSettings>(RELATIVE_SETTINGS).volume; }
        set {
            PersistentSettings settings = Settings;
            settings.volume = value;
            Settings = settings;
        }
    }

    public bool ShowInstructions
    {
        get { return UtilsFileIO.Load<PersistentSettings>(RELATIVE_SETTINGS).showInstructions; }
        set
        {
            PersistentSettings settings = Settings;
            settings.showInstructions = value;
            Settings = settings;
        }
    }

    public PersistentItemCounts Counts {
        get { return UtilsFileIO.Load<PersistentItemCounts>(RELATIVE_TOTALITEMS); }
        set { UtilsFileIO.Save(value, RELATIVE_TOTALITEMS); }
    }
}
