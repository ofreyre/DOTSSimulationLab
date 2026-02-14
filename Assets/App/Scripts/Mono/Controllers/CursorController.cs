using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CursorController : MonoBehaviour, IInitiable, IInstantiable
{
    public static CursorController instance;

    public enum CURSOR_STATE
    {
        invisible,
        ui,
        game
    }

    [SerializeField] RectTransform m_cursor = null;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
        State = CURSOR_STATE.invisible;
    }

    public CURSOR_STATE State
    {
        set
        {
            switch (value)
            {
                case CURSOR_STATE.invisible:
                    m_cursor.gameObject.SetActive(false);
                    SystemRenderCursor.instance.Enabled = false;
                    enabled = false;
                    break;
                case CURSOR_STATE.ui:
                    m_cursor.gameObject.SetActive(true);
                    SystemRenderCursor.instance.Enabled = false;
                    enabled = true;
                    break;
                case CURSOR_STATE.game:
                    m_cursor.gameObject.SetActive(false);
                    SystemRenderCursor.instance.Enabled = true;
                    enabled = false;
                    break;
            }
        }
    }

    void Update()
    {
        m_cursor.position = Input.mousePosition + new Vector3(7, -9, 0);
    }
}
