using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameState_MainMenu : State
{
    public GameObject m_mainBkg;
    public GameObject m_panelView;
    public GameObject m_player;
    public GameObject m_btnLoad;
    public State m_loadState;

    private void OnEnable()
    {
        m_mainBkg.SetActive(true);
        m_panelView.SetActive(true);
        m_player.SetActive(true);
        m_btnLoad.SetActive(PersistenceManager.instance.SavedGameExist);
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;
    }

    public void OnInstructions(bool display)
    {
        m_panelView.SetActive(!display);
        if (display)
        {
            InstructionsController.instance.OpenInMainMenu();
        }
        else
        {
            InstructionsController.instance.Close();
        }
    }

    public void OnDifficultyLevel(int difficultyLevel)
    {
        EditionToRuntimeData.DifficultyLevel = difficultyLevel;
        m_panelView.SetActive(false);
        CursorController.instance.State = CursorController.CURSOR_STATE.invisible;
        Exit();
    }

    public void OnLoad()
    {
        m_panelView.SetActive(false);
        enabled = false;
        CursorController.instance.State = CursorController.CURSOR_STATE.invisible;
        m_loadState.enabled = true;
    }

    public void OnQuit()
    {
        GameGlobals.SetSystemsEnable(false);
        StartCoroutine(Quit());
    }

    IEnumerator Quit()
    {
        yield return null;
        Application.Quit();
    }
}
