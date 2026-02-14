using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : MonoBehaviour, IInstantiable
{
    public static EventManager instance;

    public delegate void D_Event();
    public delegate void D_EventBool(bool value);
    public delegate void D_EventInt(int index);
    public delegate void D_EventIntFloat(int index, float value);
    //public delegate void D_ItemCollected(int projectile, int amount);

    public event D_EventIntFloat OnProjectileCollected;
    public event D_EventIntFloat OnLifeCollected;
    public event D_EventIntFloat OnLifeMaxCollected;
    public event D_EventIntFloat OnSpeedCollected;
    public event D_Event OnStateFinish;
    public event D_Event OnGameReady;
    public event D_EventBool OnGameEnd;
    public event D_EventInt OnGenarationAmountChange;
    public event D_EventInt OnEnemySpawnEnd;
    public event D_Event OnPrepareGoMain;
    public event D_Event OnGoMain;
    public event D_Event OnPrepareRestart;
    public event D_Event OnRestart;
    public event D_Event OnGameSaved;

    public void InitInstance()
    {
        instance = this;
    }

    public static void DispatchOnProjectileCollected(int index, float amount)
    {
        if (instance.OnProjectileCollected != null)
        {
            instance.OnProjectileCollected(index, amount);
        }
    }

    public static void DispatchOnLifeCollected(int index, float amount)
    {
        if (instance.OnLifeCollected != null)
        {
            instance.OnLifeCollected(index, amount);
        }
    }

    public static void DispatchOnLifeMaxCollected(int index, float amount)
    {
        if (instance.OnLifeMaxCollected != null)
        {
            instance.OnLifeMaxCollected(index, amount);
        }
    }

    public static void DispatchOnSpeedCollected(int index, float amount)
    {
        if (instance.OnSpeedCollected != null)
        {
            instance.OnSpeedCollected(index, amount);
        }
    }

    public static void DispatchOnFinish()
    {
        if (instance.OnStateFinish != null)
        {
            instance.OnStateFinish();
        }
    }

    public static void DispatchOnGameReady()
    {
        if (instance.OnGameReady != null)
        {
            instance.OnGameReady();
        }
    }

    public static void DispatchOnGameEnd(bool value)
    {
        if (instance.OnGameEnd != null)
        {
            instance.OnGameEnd(value);
        }
    }

    public static void DispatchOnPrepareGoMain()
    {
        if (instance.OnPrepareGoMain != null)
        {
            instance.OnPrepareGoMain();
        }
    }

    public static void DispatchOnGoMain()
    {
        if (instance.OnGoMain != null)
        {
            instance.OnGoMain();
        }
    }

    public static void DispatchOnPrepareRestart()
    {
        if (instance.OnPrepareRestart != null)
        {
            instance.OnPrepareRestart();
        }
    }

    public static void DispatchOnRestart()
    {
        if (instance.OnRestart != null)
        {
            instance.OnRestart();
        }
    }

    public static void DispatchOnGameSaved()
    {
        if (instance.OnGameSaved != null)
        {
            instance.OnGameSaved();
        }
    }

    public static void DispatchOnGenarationAmountChange(int value)
    {
        if (instance.OnGenarationAmountChange != null)
        {
            instance.OnGenarationAmountChange(value);
        }
    }

    public static void DispatchOnEnemySpawnEnd(int value)
    {
        if (instance.OnEnemySpawnEnd != null)
        {
            instance.OnEnemySpawnEnd(value);
        }
    }
}
