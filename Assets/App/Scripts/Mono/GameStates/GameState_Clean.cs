using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;

public class GameState_Clean : State, IInitiable
{
    public State m_stateGoMain;
    public GameObject m_mainBkg;

    bool m_restart;

    public void Init()
    {
        EventManager.instance.OnPrepareRestart += OnPrepareRestart;
        EventManager.instance.OnPrepareGoMain += OnPrepareExitGame;
    }

    void OnPrepareRestart()
    {
        m_restart = true;
    }

    void OnPrepareExitGame()
    {
        m_restart = false;
    }

    private void OnEnable()
    {
        StartCoroutine(RestartByFrame());
    }


    IEnumerator RestartByFrame()
    {
        m_mainBkg.SetActive(true);
        GameGlobals.SetSystemsEnable(false);

        for (int i = 0; i < 2; i++)
        {
            yield return null;
        }

        for (int i = 0; i < 2; i++)
        {
            yield return null;
        }

        EntityQuery query = GameGlobals.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<TagSurvival>());
        GameGlobals.EntityManager.DestroyEntity(query);

        for (int i = 0; i < 2; i++)
        {
            yield return null;
        }

        ClearNativeCollections();

        Exit();
    }

    void ClearNativeCollections()
    {
        JSystemSpriteSheetAnimation.m_animationSprites.Dispose();
        JSystemNPC.m_npcProjectiles.Dispose();
        JSystemNPC.m_npcStateAnimationData.Dispose();
        JSystemNPC.m_npcShootOffsetY.Dispose();
        CreationalTemplates.Clean();
    }

    protected override void Exit()
    {
        enabled = false;
        if (m_restart)
        {
            m_nextState.enabled = true;
        }
        else
        {
            m_stateGoMain.enabled = true;
        }
    }

    void OnDestroy()
    {
        CreationalTemplates.Clean();
    }
}
