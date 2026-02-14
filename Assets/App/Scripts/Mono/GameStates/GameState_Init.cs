using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameState_Init : State
{
    void Start()
    {
        Run();
    }

    void Run()
    {
        GameGlobals.SetSystemsEnable(false);
        InitInstantiables();
        InitInitiables();
        Exit();

        Destroy(this);
    }

    void InitInstantiables()
    {
        IInstantiable[] instantiable = GetComponents<IInstantiable>();
        for (int i = 0; i < instantiable.Length; i++)
        {
            instantiable[i].InitInstance();
        }
    }

    void InitInitiables()
    {
        IInitiable[] initiable = GetComponents<IInitiable>();
        for (int i = 0; i < initiable.Length; i++)
        {
            initiable[i].Init();
        }
    }
}
