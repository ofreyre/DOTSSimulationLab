using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HordesController : MonoBehaviour, IInstantiable
{
    class DisplayedHorde
    {
        public RectTransform icon;
        public float time;
    }

    public static HordesController instance;

    public RectTransform m_bar;
    public GameObject iconPrefab;
    List<DisplayedHorde> m_displayedHordes;

    float m_timeToview;

    public void InitInstance()
    {
        instance = this;
    }

    public void InitHordes(int hordeIndex, int waveIndex, float waveTime)
    {
        m_displayedHordes = new List<DisplayedHorde>();
        float accumulatedTime = 0;

        for(int i=0;i < hordeIndex; i++)
        {
            accumulatedTime += CreationalTemplates.m_hordes[i].timeLength;
        }

        if (waveIndex == 0 && CreationalTemplates.m_hordes[hordeIndex].waves[0].spawnTimeDelay > waveTime)
        {
            AddIcon(CreationalTemplates.m_hordes[hordeIndex], 0, ref accumulatedTime);
        }
        else
        {
            accumulatedTime += CreationalTemplates.m_hordes[hordeIndex].timeLength;
        }

        for (int i = hordeIndex + 1; i < CreationalTemplates.m_hordes.Length; i++)
        {
            AddIcon(CreationalTemplates.m_hordes[i], 0, ref accumulatedTime);
        }

        float barSize = m_bar.sizeDelta.x;
        m_timeToview = barSize / accumulatedTime;
    }

    void AddIcon(TemplateHorde horde, int wave, ref float accumulatedTime)
    {
        float waveTime = accumulatedTime + horde.waves[wave].spawnTimeDelay;
        AddIcon(horde.icon, waveTime, m_displayedHordes, true);
        accumulatedTime += horde.TimeLengthFromWave(wave);
    }

    void AddIcon(Sprite icon, float time, List<DisplayedHorde> list, bool active)
    {
        RectTransform hordeView = Instantiate(iconPrefab).GetComponent<RectTransform>();
        hordeView.SetParent(m_bar);
        hordeView.GetComponent<Image>().sprite = icon;
        hordeView.gameObject.SetActive(active);
        list.Add(
            new DisplayedHorde
            {
                icon = hordeView,
                time = time
            });
    }

    public void UpdateView(float time)
    {
        for(int i=0;i< m_displayedHordes.Count;i++)
        {
            UpdateHordePosition(m_displayedHordes[i], time, m_timeToview);
        }
        if(m_displayedHordes.Count > 0 && m_displayedHordes[0].icon.localPosition.x < 0)
        {
            DisplayedHorde horde = m_displayedHordes[0];
            m_displayedHordes.RemoveAt(0);
            Destroy(horde.icon.gameObject);
        }
    }

    void UpdateHordePosition(DisplayedHorde horde, float time, float timeToview)
    {
        horde.icon.localPosition = new Vector3((horde.time - time) * timeToview, 0, 0);
    }

    public void Clear()
    {
        if (m_displayedHordes != null)
        {
            for (int i = 0; i < m_displayedHordes.Count; i++)
            {
                Destroy(m_displayedHordes[i].icon.gameObject);
            }
        }
        m_displayedHordes.Clear();
    }
}
