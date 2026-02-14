using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

//[DisableAutoCreation]
public class SystemUserInput : ComponentSystem
{
    public static SystemUserInput instance;

    public bool flipped = false;

    public float3 m_desirePosition = float3.zero;
    float3 m_bodyScale;

    protected override void OnCreate()
    {
        base.OnCreate();
        instance = this;
    }

    protected override void OnStartRunning()
    {
        base.OnStartRunning();

        //GameFlowManager.instance.m_arrowToProjectiles.rotation = Quaternion.LookRotation(GameGlobals.PlayerPosition - GameGlobals.instance.m_projectilesCenter, Vector3.up);
    }

    protected override void OnUpdate()
    {
        //float t = Time.time;
        float t = (float)Time.ElapsedTime;
        m_desirePosition = GameGlobals.PlayerPosition;
        if (Input.anyKey)
        {
            int weapon = WeaponController.instance.Weapon;
            int newWeapon = weapon;
            for (int i = 0; i < (int)KeyCode.Alpha6 - (int)KeyCode.Alpha1 + 1; i++)
            {
                //Debug.Log((KeyCode.Alpha1 + i)+"      " +(KeyCode.Alpha1 + i));
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    newWeapon = i;
                }
            }
            if (newWeapon != weapon)
            {
                WeaponController.instance.Weapon = newWeapon;
            }

            bool move = false;
            if (Input.GetKey(KeyCode.A))
            {
                m_desirePosition.x -= 2;
                move = true;
            }
            else if (Input.GetKey(KeyCode.D))
            {
                m_desirePosition.x += 2;
                move = true;
            }

            if (Input.GetKey(KeyCode.S))
            {
                m_desirePosition.y -= 2;
                move = true;
            }
            else if (Input.GetKey(KeyCode.W))
            {
                m_desirePosition.y += 2;
                move = true;
            }

            if (move)
            {
                CompassController.instance.UpdateCompass();
            }

            if(Input.GetKey(KeyCode.P))
            {
                SettingsController.instance.OnOpen();
            }

        }

        float3 mousePosition = GameGlobals.MousePosition;
        float3 bodyPosition = JSystemLocalToWorld.BodyPosition;
        Vector3 bodyPointAt = math.normalizesafe(new float3(mousePosition.x, mousePosition.y, bodyPosition.z) - bodyPosition);
        if (bodyPointAt != Vector3.zero)
        {
            float angle = 0;
            if (bodyPointAt.x < 0)
            {
                if (flipped)
                {
                    flipped = false;
                    JSystemLocalToWorld.BodyFlipX = false;
                }
                angle = math.degrees(math.atan2(-bodyPointAt.y, -bodyPointAt.x));
            }
            else
            {
                if (!flipped)
                {
                    flipped = true;
                    JSystemLocalToWorld.BodyFlipX = true;
                }
                angle = math.degrees(math.atan2(bodyPointAt.y, bodyPointAt.x));
            }
            //Debug.Log("angle = " + angle);
            JSystemLocalToWorld.BodyRotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        if (Input.GetMouseButton(0))
        {
            WeaponController.instance.Shoot(mousePosition, t);
        }
        else if(Input.GetMouseButtonUp(0))
        {
            WeaponController.instance.StopShooting();
        }
    }

    public void UpdateGunFlipX()
    {
        JSystemLocalToWorld.GunFlipX = flipped;
    }

    public static void Clear()
    {
    }
}
