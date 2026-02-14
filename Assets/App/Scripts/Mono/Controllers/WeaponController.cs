using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Mathematics;
using Unity.Entities;

public struct WeaponSetting
{
    public Sprite icon;
    public int audioIndex;
    public float cooldown;
}

public class WeaponController : MonoBehaviour, IInstantiable, IInitiable
{
    public static WeaponController instance;
    [SerializeField] TextMeshProUGUI m_projectilesView = null;
    public WeaponSetting[] m_projectilesSettings;
    [SerializeField] Image m_weaponImage = null;
    [HideInInspector] public int[] m_projectilesAmount;
    [HideInInspector] public float[] m_gunVerticalAnimation;
    public TemplateGun m_gunTemplate;
    public float3 m_projectileLocalOrigin;
    public float m_tremorForce = 0.1f;

    [HideInInspector] public List<AudioClip> m_weaponShotClips = new List<AudioClip>();
    AudioSource m_audioPlayer;
    int m_currentWeapon;
    int m_currentProjectiles;
    float m_cooldown;
    float m_projectileNextTime;
    Coroutine m_cameraShotEffect;
    WaitForSeconds m_cameraShotEffectWait;
    [HideInInspector] public bool m_shooting;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        EventManager.instance.OnProjectileCollected += OnProjectileCollected;
        m_audioPlayer = gameObject.AddComponent<AudioSource>();
        m_audioPlayer.loop = true;
        m_cameraShotEffectWait = new WaitForSeconds(0.05f);
        EventManager.instance.OnGameEnd += OnGameEnd;
    }

    public void PostInit()
    {
        m_currentWeapon = 0;
        Projectiles = 1000;
        m_projectilesAmount = new int[m_projectilesSettings.Length];
        JSystemLocalToWorld.gun = FactoryEntities.instance.GetGun();
        Weapon = 0;
    }

    void OnGameEnd(bool win)
    {
        StopShooting();
        if(m_cameraShotEffect != null)
        {
            StopCoroutine(m_cameraShotEffect);
        }
    }

    public void PostInit(PersistentPlayer persistentPlayer)
    {
        m_projectilesAmount = persistentPlayer.projectiles;
        JSystemLocalToWorld.gun = FactoryEntities.instance.GetGun(persistentPlayer.weapon);
        m_currentWeapon = 0;
        m_currentProjectiles = m_projectilesAmount[m_currentWeapon];
        Weapon = persistentPlayer.weapon;
    }

    public int Projectiles
    {
        get { return m_currentProjectiles; }
        set {
            m_currentProjectiles = value;
            m_projectilesView.text = m_currentProjectiles.ToString();
        }
    }

    public int[] ProjectilesAmount
    {
        get
        {
            m_projectilesAmount[m_currentWeapon] = Projectiles;
            return m_projectilesAmount;
        }
    }

    public int Weapon {
        get { return m_currentWeapon; }
        set {
            m_projectilesAmount[m_currentWeapon] = Projectiles;
            m_currentWeapon = value;
            m_weaponImage.sprite = m_projectilesSettings[m_currentWeapon].icon;
            Projectiles = m_projectilesAmount[m_currentWeapon];
            m_cooldown = m_projectilesSettings[m_currentWeapon].cooldown;
            FactoryEntities.instance.SetGunComponents(JSystemLocalToWorld.gun, m_currentWeapon);
            JSystemLocalToWorld.gunLocalMatrix = FactoryEntities.instance.GetGunLocalMatrix(m_currentWeapon);
            SystemUserInput.instance.UpdateGunFlipX();
            m_gunTemplate = CreationalTemplates.m_guns[m_currentWeapon];
            JSystemLocalToWorld.gunLocalPosY = m_gunTemplate.localPosition.y;
            m_projectileLocalOrigin = m_gunTemplate.projectileLocalOrigin;
            JSystemLocalToWorld.UpdateGunRenderData();
        }
    }

    public float GetGunVerticalAnimationY(int frameIndex)
    {
        return m_gunVerticalAnimation[frameIndex];
    }

    public void OnProjectileCollected(int index, float amount)
    {
        TemplateEnvironmentalCollectable template = CreationalTemplates.m_collectables[index];
        AudioManager.instance.Play(template.aundioIndex);
        int weapon = (int)template.type;
        if (weapon != m_currentWeapon)
        {
            m_projectilesAmount[weapon] += (int)amount;
        }
        else
        {
            Projectiles += (int)amount;
        }
    }

    public void Shoot(float3 mousePosition, float time)
    {
        if (Projectiles > 0)
        {
            if (m_projectileNextTime < time)
            {
                if (!m_shooting)
                {
                    m_shooting = true;
                    m_audioPlayer.clip = m_weaponShotClips[m_currentWeapon];
                    m_audioPlayer.Play();
                    m_cameraShotEffect = StartCoroutine(CameraShotEffect());
                }
                int weapon = Weapon;
                float3 bulletOrigin = JSystemLocalToWorld.GunWorldPosition;  //GameGlobals.PlayerPosition;
                float3 projectileLocalOrigin = new float3(SystemUserInput.instance.flipped ? -m_projectileLocalOrigin.x : m_projectileLocalOrigin.x,
                    m_projectileLocalOrigin.y, m_projectileLocalOrigin.z);
                Matrix4x4 gunMatrix = GameGlobals.EntityManager.GetComponentData<RenderFrameData>(JSystemLocalToWorld.gun).matrix;
                projectileLocalOrigin = gunMatrix.MultiplyPoint3x4(projectileLocalOrigin);
                bulletOrigin = projectileLocalOrigin;

                //Vector3 shootDirection = math.normalizesafe(new float3(mousePosition.x, mousePosition.y, bulletOrigin.z) - bulletOrigin);

                //Vector3 shootDirection = math.normalize(projectileLocalOrigin);
                Vector3 shootDirection = gunMatrix.MultiplyVector(new Vector3(SystemUserInput.instance.flipped ? 1 : -1, 0, 0));

                if (shootDirection != Vector3.zero)
                {
                    //float3 bulletPosition = bulletOrigin;// + (float3)shootDirection * 0.5f;
                    FactoryEntities.instance.SpawnProjectile(1, weapon, bulletOrigin, shootDirection, false);

                    if (weapon != 4)
                    {
                        Projectiles--;
                    }
                    else
                    {
                        shootDirection = Quaternion.AngleAxis(-15, Vector3.forward) * shootDirection;
                        shootDirection.z = 0;
                        FactoryEntities.instance.SpawnProjectile(1, weapon, bulletOrigin, shootDirection, false);

                        shootDirection = Quaternion.AngleAxis(30, Vector3.forward) * shootDirection;
                        shootDirection.z = 0;
                        FactoryEntities.instance.SpawnProjectile(1, weapon, bulletOrigin, shootDirection, false);
                        Projectiles = math.max(Projectiles - 3, 0);
                    }
                    m_projectileNextTime = time + m_cooldown;
                }
            }
        }
        else if(m_shooting)
        {
            StopShooting();
        }
    }

    public void StopShooting()
    {
        m_shooting = false;
        m_audioPlayer.Stop();
    }

    IEnumerator CameraShotEffect()
    {
        while(m_shooting)
        {
            float2 direction = GameGlobals.Random.NextFloat2Direction() * (m_currentWeapon + 1) * m_tremorForce;
            float z = GameGlobals.MainCameraTransform.position.z;
            GameGlobals.MainCameraTransform.position = GameGlobals.PlayerPosition + new float3(direction, z);
            yield return m_cameraShotEffectWait;
        }

        float cameraZ = GameGlobals.MainCameraTransform.position.z;
        float3 playerPos = GameGlobals.PlayerPosition;
        GameGlobals.MainCameraTransform.position = new float3(playerPos.x, playerPos.y, cameraZ);
    }
}
