using Unity.Entities;
using Unity.Mathematics;

public struct DestructionData : IComponentData
{
    /*
     * teamID, destruction type, explosionID, is enemy
     * 
     * destruction type:
     *  -1 static collidable (trees, etc)
     *  0 destroy immediatelly
     *  1 die
     *  2 player
     *  
     *  is enemy:
     *   0 not enemy
     *   1 enemy
     */
    public int4 Value; //teamID, destrucyionType : destroy or die (-1, 0, 1), explosionID
}
