using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlinkComponent : MonoBehaviour
{
    public float m_lapseDuration = 1.5f;
    public int m_loop = 5;
    public Behaviour[] m_blinkingObjects;
    WaitForSeconds m_lapse;
    

    private void Awake()
    {
        m_lapse = new WaitForSeconds(m_lapseDuration);
    }

    void OnEnable()
    {
        StartCoroutine(Run());
    }

    // Update is called once per frame
    IEnumerator Run()
    {
        int blinkCount = 0;
        while (m_loop == -1 || blinkCount < m_loop)
        {
            yield return m_lapse;
            for (int k = 0; k < m_blinkingObjects.Length; k++)
            {
                m_blinkingObjects[k].enabled = !m_blinkingObjects[k].enabled;
            }
            blinkCount++;
        }
        gameObject.SetActive(false);
    }
}
