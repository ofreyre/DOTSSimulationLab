using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Entities;
using Unity.Collections;


public class PlayerLifeController : MonoBehaviour, IInstantiable, IInitiable
{
    public static PlayerLifeController instance;
    public float m_damageDuration = 1;
    public ProgressBar m_bar;
    public AudioClip m_hurtClip;
    AudioSource m_audioPlayer;


    public void InitInstance()
    {
        instance = this;
        m_audioPlayer = gameObject.AddComponent<AudioSource>();
        m_audioPlayer.clip = m_hurtClip;
    }

    public void Init()
    {
        EventManager.instance.OnLifeCollected += OnLifeCollected;
        EventManager.instance.OnLifeMaxCollected += OnLifeMaxCollected;
    }

    public float MaxValue
    {
        get { return m_bar.MaxValue; }
        set
        {
            m_bar.MaxValue = value;
        }
    }

    public float Value
    {
        get { return GameGlobals.EntityManager.GetComponentData<Life>(GameGlobals.Player).Value; }
        set
        {
            float prevVal = m_bar.Value;
            if (prevVal != value)
            {
                float val = math.min(m_bar.MaxValue, value);
                m_bar.Value = val;
                GameGlobals.EntityManager.SetComponentData(GameGlobals.Player, new Life { Value = value });

                if (prevVal > val)
                {
                    m_audioPlayer.Play();
                    DisablePlayerDamage();
                    if (val > 0)
                    {
                        Invoke("EnablePlayerDamage", m_damageDuration);
                    }
                    else
                    {
                        EventManager.DispatchOnGameEnd(false);
                    }
                }
            }
        }
    }

    public bool FullLife
    {
        get { return m_bar.Value == m_bar.MaxValue; }
    }

    public void UpdateMaxLife()
    {
        MaxValue = GameGlobals.EntityManager.GetComponentData<Life>(GameGlobals.Player).Value;
    }

    public void UpdateLife()
    {
        Value = GameGlobals.EntityManager.GetComponentData<Life>(GameGlobals.Player).Value;
    }

    void DisablePlayerDamage()
    {
        JSystemPlayerDamage.instance.Enabled = false;
    }

    void EnablePlayerDamage()
    {
        JSystemPlayerDamage.instance.Enabled = true;
    }

    void OnLifeCollected(int index, float amount)
    {
        PalyFX(index);
        if (!FullLife)
        {
            AudioManager.instance.Play(CreationalTemplates.m_collectables[index].aundioIndex);
            Value += amount;
        }
    }

    void OnLifeMaxCollected(int index, float amount)
    {
        PalyFX(index);
        AudioManager.instance.Play(CreationalTemplates.m_collectables[index].aundioIndex);
        MaxValue += amount;
    }

    void PalyFX(int index)
    {
        TemplateEnvironmentalCollectable template = CreationalTemplates.m_collectables[index];
        AudioManager.instance.Play(template.aundioIndex);
    }
}
