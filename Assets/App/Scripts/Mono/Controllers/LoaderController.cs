using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LoaderController : MonoBehaviour, IInstantiable, IInitiable
{
    public static LoaderController instance;
    public GameObject m_container;
    public ProgressBar m_bar;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
    }

    public bool Visible {
        get { return m_container.activeSelf; }
        set { m_container.SetActive(value); }
    }

    public float MaxValue {
        get { return m_bar.MaxValue; }
        set
        {
            m_bar.MaxValue = value;
        }
    }

    public float Value
    {
        get { return m_bar.Value; }
        set
        {
            m_bar.Value = value;
        }
    }
}
