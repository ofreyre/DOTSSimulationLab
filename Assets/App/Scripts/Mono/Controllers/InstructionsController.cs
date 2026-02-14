using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InstructionsController : MonoBehaviour, IInstantiable
{
    public static InstructionsController instance;
    public GameObject m_panel;
    public GameObject m_dontShowAgain;
    public Toggle m_dontShowAgainToggle;
    public GameObject m_closeFromMainMenu;
    public GameObject m_closeFromGame;

    public void InitInstance()
    {
        instance = this;
    }

    public void OpenInMainMenu()
    {
        m_dontShowAgain.SetActive(false);
        m_closeFromMainMenu.SetActive(true);
        m_closeFromGame.SetActive(false);
        m_panel.SetActive(true);
    }
    public void OpenInGame()
    {
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;
        m_dontShowAgain.SetActive(true);
        m_closeFromMainMenu.SetActive(false);
        m_closeFromGame.SetActive(true);
        m_panel.SetActive(true);
    }

    public void OnDontShowAgainChange()
    {
        PersistenceManager.instance.ShowInstructions = !m_dontShowAgainToggle.isOn;
    }

    public void Close()
    {
        m_panel.SetActive(false);
    }
}
