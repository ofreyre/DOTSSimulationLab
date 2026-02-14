using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;

public class CreationalTemplates
{
    public static TemplatePlayer m_player;
    public static NativeArray<TemplateSimpleNPC> m_simpleNPCs;
    public static NativeArray<TemplateNPC> m_NPCs;
    public static TemplateHorde[] m_hordes;

    public static TemplateProjectile[] m_projectiles;
    public static TemplateSeekerProjectile[] m_seekerProjectiles;
    public static TemplateExplosion[] m_explosions;

    public static NativeArray<TemplateEnvironmentalCollidable> m_collidables;
    public static TemplateEnvironmentalNonCollidable[] m_noncollidable;

    public static NativeArray<TemplateEnvironmentalCollectable> m_collectables;

    public static TemplateEnvironmentalNonCollidable m_gameCursor;
    public static TemplateGun[] m_guns;

    public static void Clean()
    {
        if (m_collidables.IsCreated)
        {
            m_collidables.Dispose();
            m_collectables.Dispose();
            m_simpleNPCs.Dispose();
            m_NPCs.Dispose();
        }
    }
}
