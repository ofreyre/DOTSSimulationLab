using UnityEditor;

namespace Deconstetris
{
    public class Menues
    {
        [MenuItem("Survival/Characters/New player settings")]
        [MenuItem("Assets/Survival/Characters/New player settings")]
        public static void NewPlayerSettings()
        {
            UtilsScriptableObject.CreateAsset<PlayerSettings>();
        }

        [MenuItem("Survival/Characters/New simple NPC settings")]
        [MenuItem("Assets/Survival/Characters/New simple NPC settings")]
        public static void NewSimpleNPCsettings()
        {
            UtilsScriptableObject.CreateAsset<SimpleNPCsettings>();
        }

        [MenuItem("Survival/Characters/New NPC settings")]
        [MenuItem("Assets/Survival/Characters/New NPC settings")]
        public static void NewNPCsettings()
        {
            UtilsScriptableObject.CreateAsset<NPCsettings>();
        }

        [MenuItem("Survival/Survival/Hordes/New wave")]
        [MenuItem("Assets/Survival/Hordes/New wave")]
        public static void NewEnemyWave()
        {
            UtilsScriptableObject.CreateAsset<HordeWave>();
        }

        [MenuItem("Survival/Survival/Hordes/New horde")]
        [MenuItem("Assets/Survival/Hordes/New horde")]
        public static void NewEnemyHorde()
        {
            UtilsScriptableObject.CreateAsset<Horde>();
        }

        [MenuItem("Survival/Survival/Hordes/New enemy rect horde")]
        [MenuItem("Assets/Survival/Hordes/New enemy rect horde")]
        public static void NewEnemyRectHorde()
        {
            UtilsScriptableObject.CreateAsset<EnemyRectHorde>();
        }

        [MenuItem("Survival/Survival/Hordes/New enemy circular horde")]
        [MenuItem("Assets/Survival/Hordes/New circular rect horde")]
        public static void NewEnemyCircularHorde()
        {
            UtilsScriptableObject.CreateAsset<EnemyCircularHorde>();
        }

        [MenuItem("Survival/Survival/Destruction/New projectile settings")]
        [MenuItem("Assets/Survival/Destruction/New projectile settings")]
        public static void NewProjectileSettings()
        {
            UtilsScriptableObject.CreateAsset<ProjectileSettings>();
        }

        [MenuItem("Survival/Survival/Destruction/New seeker projectile settings")]
        [MenuItem("Assets/Survival/Destruction/New seeker projectile settings")]
        public static void NewSeekerProjectileSettings()
        {
            UtilsScriptableObject.CreateAsset<SeekerProjectileSettings>();
        }

        [MenuItem("Survival/Survival/Destruction/New explosion settings")]
        [MenuItem("Assets/Survival/Destruction/New explosion settings")]
        public static void NewExplosionSettings()
        {
            UtilsScriptableObject.CreateAsset<ExplosionSettings>();
        }

        [MenuItem("Survival/Survival/Static objects/New non collidable settings")]
        [MenuItem("Assets/Survival/Static objects/New non collidable settings")]
        public static void NewStaticObjectRenderSettings()
        {
            UtilsScriptableObject.CreateAsset<StaticObjectRenderSettings>();
        }

        [MenuItem("Survival/Survival/Static objects/New collidable settings")]
        [MenuItem("Assets/Survival/Static objects/New collidable settings")]
        public static void NewCollidableSettings()
        {
            UtilsScriptableObject.CreateAsset<CollidableSettings>();
        }

        [MenuItem("Survival/Survival/Static objects/New collectable settings")]
        [MenuItem("Assets/Survival/Static objects/New collectable settings")]
        public static void NewCollectableSettings()
        {
            UtilsScriptableObject.CreateAsset<CollectableSettings>();
        }

        [MenuItem("Survival/Survival/Static objects/New sprite animation")]
        [MenuItem("Assets/Survival/Static objects/New sprite animation")]
        public static void NewSpriteAnimation()
        {
            UtilsScriptableObject.CreateAsset<SpriteAnimation>();
        }

        [MenuItem("Survival/Survival/New terrain")]
        [MenuItem("Assets/Survival/New terrain")]
        public static void NewTerrainSettings()
        {
            UtilsScriptableObject.CreateAsset<TerrainSettings>();
        }

        [MenuItem("Survival/Survival/New game data base")]
        [MenuItem("Assets/Survival/New game data base")]
        public static void NewGameDB()
        {
            UtilsScriptableObject.CreateAsset<GameDB>();
        }
    }
}

