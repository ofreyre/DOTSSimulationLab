using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class EnemiesCountController : MonoBehaviour, IInstantiable, IInitiable
{
    public static EnemiesCountController instance;

    [SerializeField] TextMeshProUGUI m_enemiesUI = null;
    int m_enemies;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        EventManager.instance.OnEnemySpawnEnd += OnEnemySpawnEnd;
    }

    void OnEnemySpawnEnd(int amount)
    {
        EnemiesCount += amount;
    }

    public int EnemiesCount {
        get { return m_enemies; }
        set {
            m_enemies = value;
            m_enemiesUI.text = value.ToString();
        }
    }
}
