using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class State : MonoBehaviour
{
    public MonoBehaviour m_nextState;

    void Start()
    {
        
    }

    protected virtual void Exit()
    {
        enabled = false;
        if (m_nextState != null)
        {
            m_nextState.enabled = true;
        }
    }
}
