using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameState_Play : State, IInstantiable, IInitiable
{
    public static GameState_Play instance;

    [SerializeField] GameObject m_mainBkg = null;
    [SerializeField] GameObject m_player = null;
    [SerializeField] GameObject m_newHordeMessage = null;
    [SerializeField] GameObject m_btnMain = null;
    [SerializeField] GameObject m_winMessage = null;
    [SerializeField] GameObject m_loseMessage = null;
    [SerializeField] int m_approximationEnemyCount = 500;
    [SerializeField] int m_checkEndEnemyCount = 200;
    [SerializeField] float m_approximationDelay = 30;
    [SerializeField] float m_checkEndDelay = 5;
    [SerializeField] float m_messageOffsetTime = 20;


    Coroutine m_spawnHorde;
    [HideInInspector]public int m_hordeIndex;
    [HideInInspector]public int m_waveIndex;
    int m_wavesCount;
    WaitForSeconds m_approximationWait;
    WaitForSeconds m_checkEndWait;
    WaitForSeconds m_enemySpawnEndWait;
    //bool m_spawningEnemy;
    //bool m_spawnCollectables;
    [HideInInspector] public float m_hordesTime = 0;
    [HideInInspector] public float m_waveTime = 0;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        m_approximationWait = new WaitForSeconds(m_approximationDelay);
        m_checkEndWait = new WaitForSeconds(m_checkEndDelay);
        m_enemySpawnEndWait = new WaitForSeconds(1);
    }

    void OnEnable()
    {
        m_mainBkg.SetActive(false);
        m_player.SetActive(false);
        if(PersistenceManager.instance.ShowInstructions)
        {
            Vector3 playerPos = GameGlobals.PlayerPosition;
            Camera.main.transform.position = new Vector3(playerPos.x, playerPos.y, Camera.main.transform.position.z);
            GameGlobals.SetDynamicSystemsEnable(false);
            InstructionsController.instance.OpenInGame();
        }
        else
        {
            Begin();
        }
    }

    public void Continue()
    {
        InstructionsController.instance.Close();
        GameGlobals.SetDynamicSystemsEnable(true);
        CursorController.instance.State = CursorController.CURSOR_STATE.game;
        Begin();
    }

    void Begin()
    {
        System.GC.Collect();
        EventManager.instance.OnGameEnd += End;
        EventManager.instance.OnEnemySpawnEnd += OnEnemySpawnEnd;
        EventManager.instance.OnRestart += OnExitGame;
        EventManager.instance.OnGoMain += OnExitGame;

        JSystemLocalToWorld.RotatePlayer(0);
        //m_spawnHorde = StartCoroutine(SpawnHorde());
        m_spawnHorde = StartCoroutine(ControllHordes());
        AudioManager.instance.Volume = PersistenceManager.instance.Settings.volume;
        CursorController.instance.State = CursorController.CURSOR_STATE.game;
    }

    public void SetHorde(int hordeIndex, int waveIndex, bool spawnCollectables, float hordesTime, float waveTime)
    {
        m_hordeIndex = hordeIndex;
        m_waveIndex = waveIndex;
        //m_spawnCollectables = spawnCollectables;
        m_hordesTime = hordesTime;
        m_waveTime = waveTime;
    }

    IEnumerator SpawnHorde()
    {
        int hordesCount = CreationalTemplates.m_hordes.Length;
        //HordesController.instance.Run(m_hordeIndex, m_waveIndex);
        while (m_hordeIndex < hordesCount)
        {
            TemplateHorde template = CreationalTemplates.m_hordes[m_hordeIndex];
            m_wavesCount = template.waves.Length;
            /*if (m_spawnCollectables)
            {
                CollectablesGenerator.instance.Spawn(template.collectableSpawns);
                JSpatialPartitionCollectables.instance.Enabled = true;
            }*/
            while (m_waveIndex < m_wavesCount)
            {
                if(m_waveIndex == 0)
                {
                    m_newHordeMessage.SetActive(true);
                    CollectablesGenerator.instance.Spawn(template.collectableSpawns);
                    JSpatialPartitionCollectables.instance.Enabled = true;
                }
                TemplateHordeWave wave = template.waves[m_waveIndex];
                yield return new WaitForSeconds(wave.spawnTimeDelay);
                //m_spawningEnemy = true;
                HordeWaveGenerator.instance.Spawn(wave);
                /*while (m_spawningEnemy)
                {
                    yield return m_enemySpawnEndWait;
                }*/
                m_waveIndex++;
            }
            m_waveIndex = 0;
            //m_spawnCollectables = true;
            m_hordeIndex++;
        }
        //Approximate last enemies
        while (EnemiesCountController.instance.EnemiesCount > 0)
        {
            int enemiyCount = EnemiesCountController.instance.EnemiesCount;
            if (enemiyCount > m_checkEndEnemyCount)
            {
                yield return m_approximationWait;
            }
            else
            {
                yield return m_checkEndWait;
            }
            if (JSystemSpatialPartition.m_spatialPartitionRender.Count() < m_approximationEnemyCount)
            {
                JSystemApproximateEnemies.instance.Enabled = true;
            }
        }
        End(true);
    }

    IEnumerator ControllHordes()
    {
        int hordesCount = CreationalTemplates.m_hordes.Length;
        TemplateHorde templateHorde = CreationalTemplates.m_hordes[m_hordeIndex];
        TemplateHordeWave templateHordeWave = templateHorde.waves[m_waveIndex];
        m_wavesCount = templateHorde.waves.Length;

        bool waveFirstStep = true;

        HordesController.instance.InitHordes(m_hordeIndex, m_waveIndex, m_waveTime);

        while (m_hordeIndex < hordesCount)
        {
            if(waveFirstStep && m_waveIndex == 0 && m_waveTime > templateHordeWave.spawnTimeDelay - m_messageOffsetTime)
            {
                //if (m_spawnCollectables)
                {
                    CollectablesGenerator.instance.Spawn(templateHorde.collectableSpawns);
                    JSpatialPartitionCollectables.instance.Enabled = true;
                }
                //m_spawnCollectables = true;
                m_newHordeMessage.SetActive(true);
                waveFirstStep = false;
            }
            if(m_waveTime > templateHordeWave.spawnTimeDelay)
            {
                //m_spawningEnemy = true;
                HordeWaveGenerator.instance.Spawn(templateHordeWave);
                m_waveIndex++;
                if (m_waveIndex < templateHorde.waves.Length)
                {
                    templateHordeWave = templateHorde.waves[m_waveIndex];
                    m_waveTime = 0;
                }
                else
                {
                    m_hordeIndex++;

                    if (m_hordeIndex < hordesCount)
                    {
                        m_waveIndex = 0;
                        templateHorde = CreationalTemplates.m_hordes[m_hordeIndex];
                        templateHordeWave = templateHorde.waves[m_waveIndex];
                        m_waveTime = 0;
                        m_wavesCount = templateHorde.waves.Length;
                        waveFirstStep = true;
                    }
                    else
                    {
                        m_waveTime = float.MinValue;
                    }
                }
            }

            float deltaTime = Time.deltaTime;
            m_waveTime += deltaTime;
            m_hordesTime += deltaTime;
            if (m_hordeIndex < hordesCount - 1)
            {
                HordesController.instance.UpdateView(m_hordesTime);
            }
            yield return null;
        }
        //Approximate last enemies
        while (EnemiesCountController.instance.EnemiesCount > 0)
        {
            int enemiyCount = EnemiesCountController.instance.EnemiesCount;
            if (enemiyCount > m_checkEndEnemyCount)
            {
                yield return m_approximationWait;
            }
            else
            {
                yield return m_checkEndWait;
            }
            if (JSystemSpatialPartition.m_spatialPartitionRender.Count() < m_approximationEnemyCount)
            {
                JSystemApproximateEnemies.instance.Enabled = true;
            }
        }
        End(true);
    }

    public bool IsLastWave { get { return m_waveIndex == m_wavesCount - 1; } }

    void OnEnemySpawnEnd(int amount)
    {
        //m_spawningEnemy = false;
    }

    void End(bool win)
    {
        EventManager.instance.OnGameEnd -= End;
        HordeWaveGenerator.instance.Stop();
        m_newHordeMessage.SetActive(false);
        EventManager.instance.OnGameEnd -= End;
        EventManager.instance.OnEnemySpawnEnd -= OnEnemySpawnEnd;
        JSystemDestroyProjectiles.instance.Enabled = true;
        JSystemNPC.instance.Enabled = false;
        SystemUserInput.instance.Enabled = false;
        WeaponController.instance.StopShooting();
        m_btnMain.SetActive(true);
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;

        if (win)
        {
            m_winMessage.SetActive(true);
        }
        else
        {
            JSystemSetAgentsVelocity.instance.Enabled = false;
            JSystemSeek.instance.Enabled = false;
            JSystemSeparate.instance.Enabled = false;
            JSystemMove.instance.Enabled = false;
            StopCoroutine(m_spawnHorde);
            m_spawnHorde = null;
            JSystemLocalToWorld.RotatePlayer(90);

            m_loseMessage.SetActive(true);
        }
    }

    void OnExitGame()
    {
        EventManager.instance.OnRestart -= OnExitGame;
        EventManager.instance.OnGoMain -= OnExitGame;
        if (m_spawnHorde != null)
        {
            StopCoroutine(m_spawnHorde);
        }
        HordeWaveGenerator.instance.Stop();
        m_newHordeMessage.SetActive(false);
        EventManager.instance.OnGameEnd -= End;
        EventManager.instance.OnEnemySpawnEnd -= OnEnemySpawnEnd;
        EventManager.instance.OnRestart -= OnExitGame;
        EventManager.instance.OnGoMain -= OnExitGame;
        EventManager.instance.OnEnemySpawnEnd -= OnEnemySpawnEnd;
        ExitGame();
    }

    public void ExitGame()
    {
        HordesController.instance.Clear();
        m_btnMain.SetActive(false);
        m_winMessage.SetActive(false);
        m_loseMessage.SetActive(false);
        Exit();
    }
}
