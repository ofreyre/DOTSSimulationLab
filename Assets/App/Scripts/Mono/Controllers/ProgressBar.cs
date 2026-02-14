using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProgressBar : MonoBehaviour
{
    public static ProgressBar instance;
    public RectTransform m_bar;

    float m_maxValue;
    float m_value;
    Vector2 m_barSize;
    bool initialized;

    void Start()
    {
        m_barSize = m_bar.sizeDelta;
        initialized = true;
    }

    void UpdateView()
    {
        if (initialized)
        {
            m_bar.sizeDelta = new Vector2(m_barSize.x * Mathf.Clamp(m_value, 0, m_maxValue) / m_maxValue, m_barSize.y);
        }
    }

    public float MaxValue
    {
        get { return m_maxValue; }
        set
        {
            m_maxValue = value;
            UpdateView();
        }
    }

    public float Value
    {
        get { return m_value; }
        set
        {
            m_value = value;
            UpdateView();
        }
    }
}
