using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Collections;
using Unity.Mathematics;

public class TerrainGenerator : MonoBehaviour, IInstantiable, IInitiable
{
    public static TerrainGenerator instance;

    public int m_mapPower_2;
    public RawImage m_debugImage;
    public Sprite[] m_tiles;
    public Material m_material;
    public float m_grassProb = 0.3f;

    public Sprite[] m_bkgSprites;
    public Material m_bkgMaterial;
    public int m_bkgLength = 8;

    [HideInInspector]
    public float[] m_map;
    [HideInInspector]
    public int m_sideLength;
    [HideInInspector]
    public int m_bkgSideLength;
    public static Mesh m_mesh;

    int m_tilesProssesed;

    bool isGenerating;

    public void InitInstance()
    {
        instance = this;
    }

    public void Init()
    {
        m_sideLength = (int)Mathf.Pow(2, m_mapPower_2) + 1;
        m_bkgSideLength = m_sideLength / m_bkgLength;
    }

    public void Run()
    {
        PrepareGeneration();
        StartCoroutine(Generate());
    }

    void PrepareGeneration()
    {
        m_map = new float[m_sideLength * m_sideLength];
        m_tilesProssesed = 0;
    }

    IEnumerator Generate()
    {
        StartCoroutine(_GenerateBkg());
        yield return new WaitWhile(() => isGenerating);

        StartCoroutine(_GenerateTerrain());
        yield return new WaitWhile(() => isGenerating);
        EventManager.DispatchOnFinish();
    }

    public void RunForBkg()
    {
        PrepareGeneration();
        StartCoroutine(GenerateBkb());
    }

    IEnumerator GenerateBkb()
    {
        StartCoroutine(_GenerateBkg());
        yield return new WaitWhile(() => isGenerating);
        EventManager.DispatchOnFinish();
    }

    public void Clear()
    {
        m_map = null;
    }

    public int TerrainBkgCount { get { return (m_sideLength / m_bkgLength) * (m_sideLength / m_bkgLength); } }
    public int MapTilesCount { get { return (m_sideLength * m_sideLength); } }
    public int TerrainCount { get { return (m_sideLength * m_sideLength); } }

    IEnumerator _GenerateBkg()
    {
        isGenerating = true;
        if (JSystemRenderTerrain.m_terrain.IsCreated)
        {
            JSystemRenderTerrain.m_terrainBkg.Dispose();
        }
        JSystemRenderTerrain.m_terrainBkg = new NativeArray<RenderTerrainData>((m_bkgSideLength + 1) * (m_bkgSideLength + 1), Allocator.Persistent);
        NativeArray<RenderTerrainData> terrainBkg = JSystemRenderTerrain.m_terrainBkg;

        float bkgPosZ = GameGlobals.MainCameraTransform.position.z + GameGlobals.MainCamera.farClipPlane - 4;

        float4[] bkgSprites = new float4[m_bkgSprites.Length];
        for (int i = 0; i < m_bkgSprites.Length; i++)
        {
            bkgSprites[i] = EditionToRuntimeData.GetUVspriteRect(m_bkgSprites[i].rect, m_bkgSprites[i].texture);
        }

        for (int i = 0; i < m_sideLength; i+= m_bkgLength)
        {
            for (int j = 0; j < m_sideLength; j += m_bkgLength)
            {
                terrainBkg[i / m_bkgLength + j / m_bkgLength * m_bkgSideLength] = new RenderTerrainData
                {
                    matrix = Matrix4x4.TRS(new Vector3(i, j, bkgPosZ), Quaternion.identity, new Vector3(m_bkgLength, m_bkgLength, 1)),
                    frame = bkgSprites[GameGlobals.Random.NextInt(bkgSprites.Length)]
                };

                m_tilesProssesed++;
                if (m_tilesProssesed % 100 == 0)
                {
                    EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                    yield return null;
                }
            }
        }
        isGenerating = false;
    }

    //Diamond-Square algorithm to generate terrain
    IEnumerator _GenerateTerrain()
    {
        isGenerating = true;
        m_map[0] = m_map[(m_sideLength - 1) * m_sideLength] = m_map[m_sideLength - 1] =
              m_map[m_sideLength - 1 + (m_sideLength - 1) * m_sideLength] = 0.8f;

        float variation = 1f;

        int randomLength = (m_sideLength - 1) / (int)math.pow(2, 4);
        float randomRange = 1;

        for (int sideLength = m_sideLength - 1; sideLength >= 2; sideLength /= 2, variation *= 0.7f)
        {
            int halfSide = sideLength / 2;

            
            for (int x = 0; x < m_sideLength - 1; x += sideLength)
            {
                for (int y = 0; y < m_sideLength - 1; y += sideLength)
                {
                    if (sideLength > randomLength)
                    {
                        m_map[x + halfSide + (y + halfSide) * m_sideLength] = GameGlobals.Random.NextFloat(randomRange);
                    }
                    else
                    {
                        //x, y is upper left corner of square
                        //calculate average of existing corners
                        float avg = m_map[x + y * m_sideLength] + //top left
                        m_map[x + sideLength + y * m_sideLength] +//top right
                        m_map[x + (y + sideLength) * m_sideLength] + //lower left
                        m_map[x + sideLength + (y + sideLength) * m_sideLength];//lower right
                        avg /= 4.0f;

                        //center is average plus random offset
                        m_map[x + halfSide + (y + halfSide) * m_sideLength] =
                        //We calculate random value in range of 2h
                        //and then subtract h so the end value is
                        //in the range (-h, +h)
                        avg + GameGlobals.Random.NextFloat(-variation, variation);
                    }

                    m_tilesProssesed++;
                    if (m_tilesProssesed % 100000 == 0)
                    {
                        EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                        yield return null;
                    }
                }
            }
            for (int x = 0; x < m_sideLength - 1; x += halfSide)
            {
                for (int y = (x + halfSide) % sideLength; y < m_sideLength - 1; y += sideLength)
                {
                    if (sideLength > randomLength)
                    {
                        m_map[x + halfSide + (y + halfSide) * m_sideLength] = GameGlobals.Random.NextFloat(randomRange);
                        if (x == 0) m_map[m_sideLength - 1 + y * m_sideLength] = GameGlobals.Random.NextFloat(randomRange);
                        if (y == 0) m_map[x + (m_sideLength - 1) * m_sideLength] = GameGlobals.Random.NextFloat(randomRange);
                    }
                    else
                    {
                        //x, y is center of diamond
                        //note we must use mod  and add DATA_SIZE for subtraction 
                        //so that we can wrap around the array to find the corners
                        float avg =
                    m_map[((x - halfSide + m_sideLength) % m_sideLength) + y * m_sideLength] + //left of center
                    m_map[((x + halfSide) % m_sideLength) + y * m_sideLength] + //right of center
                    m_map[x + ((y + halfSide) % m_sideLength) * m_sideLength] + //below center
                    m_map[x + ((y - halfSide + m_sideLength) % m_sideLength) * m_sideLength]; //above center
                        avg /= 4.0f;

                        //new value = average plus random offset
                        //We calculate random value in range of 2h
                        //and then subtract h so the end value is
                        //in the range (-h, +h)
                        avg += GameGlobals.Random.NextFloat(-variation, variation);
                        //update value for center of diamond
                        m_map[x + y * m_sideLength] = avg;

                        //wrap values on the edges, remove
                        //this and adjust loop condition above
                        //for non-wrapping values.
                        if (x == 0) m_map[m_sideLength - 1 + y * m_sideLength] = avg;
                        if (y == 0) m_map[x + (m_sideLength - 1) * m_sideLength] = avg;
                    }

                    m_tilesProssesed++;
                    if (m_tilesProssesed % 100000 == 0)
                    {
                        EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                        yield return null;
                    }
                }
            }
        }

        //Clean glass arround player and projectile spawn area to avoid having trees there
        int2 playerCenter = new int2((int)EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_projectilesCenter.x, (int)EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_projectilesCenter.y);

        float playerRadius = EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_projectilesRadius * EditionToRuntimeData.instance.DataBase.m_terrainSettings.m_projectilesRadius;
        for (int i = (int)(playerCenter.x - playerRadius); i < (int)(playerCenter.x + playerRadius); i++)
        {
            for (int j = (int)(playerCenter.y - playerRadius); j < (int)(playerCenter.y + playerRadius); j++)
            {
                if (math.distancesq(new int2(i, j), playerCenter) < playerRadius)
                {
                    m_map[i + j * m_sideLength] = 1;
                }
            }
        }


        /*
         * Generate:
         *  tile entities
         *  data structures for efficient tiles render
        */
        Dictionary<int, RenderTerrainData> terrain = new Dictionary<int, RenderTerrainData>();

        Vector2Int[] neighborhood = new Vector2Int[8];
        neighborhood[0] = new Vector2Int(-1, 1);//top left
        neighborhood[1] = new Vector2Int(0, 1);//top
        neighborhood[2] = new Vector2Int(1, 1);//top right
        neighborhood[3] = new Vector2Int(-1, 0);//left
        neighborhood[4] = new Vector2Int(1, 0);//right
        neighborhood[5] = new Vector2Int(-1, -1);//bottom left
        neighborhood[6] = new Vector2Int(0, -1);//bottom
        neighborhood[7] = new Vector2Int(1, -1);//bottom right

        int[] brushes = new int[8];
        brushes[0] = 0b00001000;//top left
        brushes[1] = 0b00001100;//top
        brushes[2] = 0b00000100;//top right
        brushes[3] = 0b00001010;//left
        brushes[4] = 0b00000101;//right
        brushes[5] = 0b00000010;//bottom left
        brushes[6] = 0b00000011;//bottom
        brushes[7] = 0b00000001;//bottom right

        Dictionary<int, Vector4> tileRects = TileRects;

        float textureWidth = m_tiles[0].texture.width;
        float textureHeight = m_tiles[0].texture.height;
        //Vector4 grassTileFrame = new Vector4(m_tiles[0].rect.width / textureWidth, m_tiles[0].rect.height / textureHeight, m_tiles[0].rect.x / textureWidth, m_tiles[0].rect.y / textureHeight);

        int grass = 0, noGrass = 0;
        //float PosZ = m_sideLength * GameGlobals.instance.m_positionYmultiplier * 2;
        float PosZ = GameGlobals.MainCameraTransform.position.z + GameGlobals.MainCamera.farClipPlane - 5;

        List<Position_Index> persistenceData = new List<Position_Index>();

        for (int i = 0; i < m_sideLength; i++)
        {
            for (int j = 0; j < m_sideLength; j++)
            {
                int index = i + j * m_sideLength;
                if (m_map[index] < m_grassProb)
                {
                    grass++;
                    terrain[index] = new RenderTerrainData
                    {
                        matrix = Matrix4x4.TRS(new Vector3(i, j, PosZ), Quaternion.identity, new Vector3(1, 1, 1)),
                        frame = tileRects[-1]
                    };

                    persistenceData.Add(new Position_Index
                    {
                        position = new Vector3(i, j, PosZ),
                        index = -1
                    });
                }
                else
                {
                    noGrass++;
                    int d = 0;
                    int tileID = 0;
                    for (int k = 0; k < neighborhood.Length; k++)
                    {
                        int i0 = i + neighborhood[k].x;
                        if (i0 >= 0 && i0 < m_sideLength)
                        {
                            int j0 = j + neighborhood[k].y;
                            if (j0 >= 0 && j0 < m_sideLength)
                            {
                                d++;
                                if (m_map[i0 + j0 * m_sideLength] < m_grassProb)
                                {
                                    tileID = tileID | brushes[k];
                                }
                            }
                        }
                    }

                    if (tileID != 0)
                    {
                        terrain[index] = new RenderTerrainData
                        {
                            matrix = Matrix4x4.TRS(new Vector3(i, j, PosZ), Quaternion.identity, new Vector3(1, 1, 1)),
                            frame = tileRects[tileID]
                        };

                        persistenceData.Add(new Position_Index
                        {
                            position = new Vector3(i, j, PosZ),
                            index = tileID
                        });
                    }
                }
            }
            m_tilesProssesed += m_sideLength;
            if (i % 100 == 0)
            {
                EventManager.DispatchOnGenarationAmountChange(m_tilesProssesed);
                yield return null;
            }
        }

        //Texture log
        /*
        Texture2D tex = new Texture2D(m_sideLength, m_sideLength, TextureFormat.ARGB32, false);

        for (int i = 0; i < m_sideLength; i++)
        {
            for (int j = 0; j < m_sideLength; j++)
            {
                int index = i * m_sideLength + j;
                Color color = m_map[index] < m_grassProb ? new Color(0, 1, 0, 1) : new Color(1, 0, 0, 1);
                tex.SetPixel(i, j, color);
            }
        }
        tex.Apply();
        m_debugImage.texture = tex;
        */


        if (JSystemRenderTerrain.m_terrain.IsCreated)
        {
            JSystemRenderTerrain.m_terrain.Dispose();
        }
        JSystemRenderTerrain.m_terrain = new NativeHashMap<int, RenderTerrainData>(terrain.Count, Allocator.Persistent);
        foreach (KeyValuePair<int, RenderTerrainData> kv in terrain)
        {
            JSystemRenderTerrain.m_terrain[kv.Key] = kv.Value;
        }

        PersistenceManager.instance.SaveTerrain(persistenceData);
        isGenerating = false;
    }

    public Dictionary<int, Vector4> TileRects {
        get
        {
            float textureWidth = m_tiles[0].texture.width;
            float textureHeight = m_tiles[0].texture.height;
            Dictionary<int, Vector4> value = new Dictionary<int, Vector4>();
            value.Add(0b00000000, new Vector4(m_tiles[5].rect.width / textureWidth, m_tiles[5].rect.height / textureHeight, m_tiles[5].rect.x / textureWidth, m_tiles[5].rect.y / textureHeight));//no grass
            value.Add(0b00001000, new Vector4(m_tiles[13].rect.width / textureWidth, m_tiles[13].rect.height / textureHeight, m_tiles[13].rect.x / textureWidth, m_tiles[13].rect.y / textureHeight));//top left, brushes[0]
            value.Add(0b00001100, new Vector4(m_tiles[2].rect.width / textureWidth, m_tiles[2].rect.height / textureHeight, m_tiles[2].rect.x / textureWidth, m_tiles[2].rect.y / textureHeight));//top, brushes[1]
            value.Add(0b00000100, new Vector4(m_tiles[12].rect.width / textureWidth, m_tiles[12].rect.height / textureHeight, m_tiles[12].rect.x / textureWidth, m_tiles[12].rect.y / textureHeight));//top right, brushes[2]
            value.Add(0b00001010, new Vector4(m_tiles[4].rect.width / textureWidth, m_tiles[4].rect.height / textureHeight, m_tiles[4].rect.x / textureWidth, m_tiles[4].rect.y / textureHeight));//left, brushes[3]
            value.Add(0b00000101, new Vector4(m_tiles[6].rect.width / textureWidth, m_tiles[6].rect.height / textureHeight, m_tiles[6].rect.x / textureWidth, m_tiles[6].rect.y / textureHeight));//right, brushes[4]
            value.Add(0b00000010, new Vector4(m_tiles[11].rect.width / textureWidth, m_tiles[11].rect.height / textureHeight, m_tiles[11].rect.x / textureWidth, m_tiles[11].rect.y / textureHeight));//botom left, brushes[5]
            value.Add(0b00000011, new Vector4(m_tiles[8].rect.width / textureWidth, m_tiles[8].rect.height / textureHeight, m_tiles[8].rect.x / textureWidth, m_tiles[8].rect.y / textureHeight));//botom, brushes[6]
            value.Add(0b00000001, new Vector4(m_tiles[10].rect.width / textureWidth, m_tiles[10].rect.height / textureHeight, m_tiles[10].rect.x / textureWidth, m_tiles[10].rect.y / textureHeight));//botom right, brushes[7]
            value.Add(0b00001111, new Vector4(m_tiles[0].rect.width / textureWidth, m_tiles[0].rect.height / textureHeight, m_tiles[0].rect.x / textureWidth, m_tiles[0].rect.y / textureHeight));//Surrounded by grass
            value.Add(0b00001110, new Vector4(m_tiles[1].rect.width / textureWidth, m_tiles[1].rect.height / textureHeight, m_tiles[1].rect.x / textureWidth, m_tiles[1].rect.y / textureHeight));//top-left corner
            value.Add(0b00001101, new Vector4(m_tiles[3].rect.width / textureWidth, m_tiles[3].rect.height / textureHeight, m_tiles[3].rect.x / textureWidth, m_tiles[3].rect.y / textureHeight));//top-right corner
            value.Add(0b00001011, new Vector4(m_tiles[7].rect.width / textureWidth, m_tiles[7].rect.height / textureHeight, m_tiles[7].rect.x / textureWidth, m_tiles[7].rect.y / textureHeight));//bottom-left corner
            value.Add(0b00000111, new Vector4(m_tiles[9].rect.width / textureWidth, m_tiles[9].rect.height / textureHeight, m_tiles[9].rect.x / textureWidth, m_tiles[9].rect.y / textureHeight));//bottom-right corner
            value.Add(0b00001001, new Vector4(m_tiles[14].rect.width / textureWidth, m_tiles[14].rect.height / textureHeight, m_tiles[14].rect.x / textureWidth, m_tiles[14].rect.y / textureHeight));//top-left bottom-right diagonal
            value.Add(0b00000110, new Vector4(m_tiles[15].rect.width / textureWidth, m_tiles[15].rect.height / textureHeight, m_tiles[15].rect.x / textureWidth, m_tiles[15].rect.y / textureHeight));//top-right bottom-left diagonal

            //Grass:
            value.Add(-1, new Vector4(m_tiles[0].rect.width / textureWidth, m_tiles[0].rect.height / textureHeight, m_tiles[0].rect.x / textureWidth, m_tiles[0].rect.y / textureHeight));
            return value;
        }
    }

    public void AddCollidable(Dictionary<int, Vector4> tileRects, NativeHashMap<int, RenderTerrainData> terrain, Position_Index persistentData)
    {
        int key = (int)persistentData.position.x + (int)persistentData.position.y * m_sideLength;
        terrain.Add(key,new RenderTerrainData
        {
            matrix = Matrix4x4.TRS(persistentData.position, Quaternion.identity, new Vector3(1, 1, 1)),
            frame = tileRects[persistentData.index]
        });
    }
}
