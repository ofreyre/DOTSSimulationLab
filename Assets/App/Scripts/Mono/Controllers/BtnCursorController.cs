using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BtnCursorController : MonoBehaviour
{
    public void OnPointerEnter()
    {
        CursorController.instance.State = CursorController.CURSOR_STATE.ui;
    }
    public void OnPointerExit()
    {
        CursorController.instance.State = CursorController.CURSOR_STATE.game;
    }
}
