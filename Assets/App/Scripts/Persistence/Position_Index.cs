using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

[System.Serializable]
public struct Position_Index
{
    public SerializableVector3 position;
    public int index;

    public static int Size { get { return SerializableVector3.Size + sizeof(int); } }
}
