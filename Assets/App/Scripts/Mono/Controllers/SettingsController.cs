using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;

public class SettingsController : MonoBehaviour, IInitiable, IInstantiable
{
    public static SettingsController instance;
    [SerializeField] GameObject m_btnDisplay = null;
    [SerializeField] GameObject m_panel = null;
    [SerializeField] Slider m_slider = null;
    public GameObject m_btnSave;
    public GameObject m_msgSaved;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        EventManager.instance.OnStateFinish += OnStateFinish;
        EventManager.instance.OnGameEnd += OnGameEnd;
    }

    void OnStateFinish()
    {
        m_panel.SetActive(false);
        m_btnDisplay.SetActive(true);
        Time.timeScale = 1;
    }

    void OnGameEnd(bool win)
    {
        m_panel.SetActive(false);
        if (!win)
        {
            m_btnDisplay.SetActive(false);
        }
    }

    public void OnOpen()
    {
        m_slider.value = PersistenceManager.instance.Settings.volume;
        m_btnDisplay.SetActive(false);
        Time.timeScale = 0;
        GameGlobals.SetDynamicSystemsEnable(false);
        WeaponController.instance.StopShooting();
        m_panel.SetActive(true);

        m_btnSave.SetActive(true);
        m_msgSaved.SetActive(false);
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;
    }

    void Close()
    {
        PersistenceManager.instance.Volume = m_slider.value;
        AudioManager.instance.Volume = m_slider.value;
        m_panel.SetActive(false);
        Time.timeScale = 1;
    }

    public void OnContinue()
    {
        GC.Collect();
        GameGlobals.SetDynamicSystemsEnable(true);
        m_btnDisplay.SetActive(true);
        Close();
        CursorController.instance.State = CursorController.CURSOR_STATE.game;
    }

    public void OnRestart()
    {
        EventManager.DispatchOnPrepareRestart();
        EventManager.DispatchOnRestart();
        Close();
        CursorController.instance.State = CursorController.CURSOR_STATE.invisible;
    }

    public void OnMain()
    {
        EventManager.DispatchOnPrepareGoMain();
        EventManager.DispatchOnGoMain();
        if (m_panel.activeSelf)
        {
            Close();
        }
    }

    public void OnSave()
    {
        CursorController.instance.State = CursorController.CURSOR_STATE.invisible;
        EventManager.instance.OnGameSaved += OnGameSaved;
        m_panel.SetActive(false);
        m_btnSave.SetActive(false);
        LoaderController.instance.MaxValue = PersistenceManager.instance.SaveItemsCount;
        LoaderController.instance.Value = 0;
        LoaderController.instance.Visible = true;
        EventManager.instance.OnGenarationAmountChange += OnGenarationAmountChange;
        PersistenceManager.instance.Save();
    }

    public void OnGenarationAmountChange(int amount)
    {
        LoaderController.instance.Value = amount;
    }

    void OnGameSaved()
    {
        EventManager.instance.OnGameSaved -= OnGameSaved;
        LoaderController.instance.Visible = false;
        m_msgSaved.SetActive(true);
        m_panel.SetActive(true);
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;
    }
}
