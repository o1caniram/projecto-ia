using UnityEngine;

/// <summary>
/// Constrói uma arena coberta de ténis de mesa em torno da mesa para substituir o fundo vazio.
/// Todos os elementos decorativos não têm colliders para não interferir com a física da bola.
/// </summary>
public class ArenaEnvironment : MonoBehaviour
{
    private bool built;

    private void Awake()
    {
        BuildArena();
    }

    public void BuildArena()
    {
        if (built)
            return;
        built = true;

        Transform root = new GameObject("PingPong Arena").transform;
        root.SetParent(transform, false);

        Material floorMat = CreateMaterial("ArenaFloor", new Color(0.11f, 0.17f, 0.27f), 0.15f, 0.35f);
        Material outerFloorMat = CreateMaterial("ArenaOuterFloor", new Color(0.16f, 0.15f, 0.14f), 0.1f, 0.2f);
        Material lineMat = CreateMaterial("ArenaLine", new Color(0.88f, 0.90f, 0.94f), 0f, 0.1f);
        Material barrierMat = CreateMaterial("ArenaBarrier", new Color(0.08f, 0.20f, 0.38f), 0.1f, 0.3f);
        Material accentMat = CreateMaterial("ArenaAccent", new Color(0.85f, 0.35f, 0.14f), 0.2f, 0.45f);
        Material wallMat = CreateMaterial("ArenaWall", new Color(0.10f, 0.12f, 0.16f), 0.05f, 0.15f);
        Material pillarMat = CreateMaterial("ArenaPillar", new Color(0.15f, 0.18f, 0.23f), 0.2f, 0.3f);
        Material benchMat = CreateMaterial("ArenaBench", new Color(0.22f, 0.25f, 0.31f), 0.1f, 0.25f);
        Material ceilingMat = CreateMaterial("ArenaCeiling", new Color(0.07f, 0.08f, 0.11f), 0f, 0.1f);
        Material lightPanelMat = CreateEmissiveMaterial("ArenaLightPanel", new Color(0.95f, 0.97f, 1f), 1.6f);

        // Chão exterior do pavilhão e tapete azul central do campo
        CreateBox(root, "OuterFloor", new Vector3(0f, -0.02f, 0f), new Vector3(16f, 0.04f, 20f), outerFloorMat);
        CreateBox(root, "CourtMat", new Vector3(0f, 0.005f, 0f), new Vector3(7.0f, 0.01f, 10.0f), floorMat);

        // Linhas brancas de delimitação do campo
        CreateBox(root, "Line_Left", new Vector3(-3.45f, 0.012f, 0f), new Vector3(0.05f, 0.004f, 9.9f), lineMat);
        CreateBox(root, "Line_Right", new Vector3(3.45f, 0.012f, 0f), new Vector3(0.05f, 0.004f, 9.9f), lineMat);
        CreateBox(root, "Line_Far", new Vector3(0f, 0.012f, 4.95f), new Vector3(6.95f, 0.004f, 0.05f), lineMat);
        CreateBox(root, "Line_Near", new Vector3(0f, 0.012f, -4.95f), new Vector3(6.95f, 0.004f, 0.05f), lineMat);

        // Barreiras baixas de torneio em volta da área de jogo
        CreateBarrier(root, "Barrier_Far", new Vector3(0f, 0.36f, 5.15f), new Vector3(7.2f, 0.72f, 0.08f), barrierMat, accentMat);
        CreateBarrier(root, "Barrier_Left", new Vector3(-3.65f, 0.36f, 0f), new Vector3(0.08f, 0.72f, 10.3f), barrierMat, accentMat);
        CreateBarrier(root, "Barrier_Right", new Vector3(3.65f, 0.36f, 0f), new Vector3(0.08f, 0.72f, 10.3f), barrierMat, accentMat);

        // Paredes e teto do pavilhão
        CreateBox(root, "Wall_Far", new Vector3(0f, 2.75f, 9.2f), new Vector3(16f, 5.5f, 0.3f), wallMat);
        CreateBox(root, "Wall_Near", new Vector3(0f, 2.75f, -9.2f), new Vector3(16f, 5.5f, 0.3f), wallMat);
        CreateBox(root, "Wall_Left", new Vector3(-7.6f, 2.75f, 0f), new Vector3(0.3f, 5.5f, 18.4f), wallMat);
        CreateBox(root, "Wall_Right", new Vector3(7.6f, 2.75f, 0f), new Vector3(0.3f, 5.5f, 18.4f), wallMat);
        CreateBox(root, "Ceiling", new Vector3(0f, 5.5f, 0f), new Vector3(16f, 0.2f, 18.8f), ceilingMat);

        // Pilares laterais e faixa decorativa na parede do fundo
        for (int i = -2; i <= 2; i++)
        {
            float z = i * 3.5f;
            CreateBox(root, "Pillar_L_" + i, new Vector3(-7.35f, 2.75f, z), new Vector3(0.35f, 5.5f, 0.45f), pillarMat);
            CreateBox(root, "Pillar_R_" + i, new Vector3(7.35f, 2.75f, z), new Vector3(0.35f, 5.5f, 0.45f), pillarMat);
        }

        CreateBox(root, "FarWallStripe", new Vector3(0f, 2.2f, 9.0f), new Vector3(9.5f, 0.14f, 0.06f), accentMat);
        CreateBox(root, "FarWallBoard", new Vector3(0f, 3.0f, 8.98f), new Vector3(4.8f, 1.1f, 0.08f), pillarMat);

        // Bancadas laterais simples
        for (int tier = 0; tier < 2; tier++)
        {
            float y = 0.28f + tier * 0.42f;
            float offset = tier * 0.55f;
            CreateBox(root, "Bench_L_" + tier, new Vector3(-5.1f - offset, y, 0.5f), new Vector3(0.55f, 0.22f, 9.0f), benchMat);
            CreateBox(root, "Bench_R_" + tier, new Vector3(5.1f + offset, y, 0.5f), new Vector3(0.55f, 0.22f, 9.0f), benchMat);
        }

        // Painéis de iluminação no teto + luzes suaves sobre a mesa
        CreateLightFixture(root, "OverheadLight_1", new Vector3(0f, 4.4f, -1.1f), lightPanelMat);
        CreateLightFixture(root, "OverheadLight_2", new Vector3(0f, 4.4f, 1.1f), lightPanelMat);
    }

    private static void CreateBarrier(
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Material bodyMat,
        Material topMat)
    {
        CreateBox(parent, name, position, scale, bodyMat);
        Vector3 topPos = position + new Vector3(0f, scale.y * 0.5f + 0.02f, 0f);
        Vector3 topScale = new Vector3(scale.x + 0.01f, 0.04f, scale.z + 0.01f);
        CreateBox(parent, name + "_Top", topPos, topScale, topMat);
    }

    private static void CreateLightFixture(Transform parent, string name, Vector3 position, Material panelMat)
    {
        CreateBox(parent, name, position, new Vector3(2.2f, 0.06f, 0.55f), panelMat);

        GameObject lightGo = new GameObject(name + "_PointLight");
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.position = position - new Vector3(0f, 0.25f, 0f);

        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 12f;
        light.intensity = 3.2f;
        light.color = new Color(1f, 0.97f, 0.92f);
        light.shadows = LightShadows.None;
    }

    private static void CreateBox(
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;
    }

    private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    private static Material CreateEmissiveMaterial(string name, Color color, float intensity)
    {
        Material mat = CreateMaterial(name, color, 0f, 0.2f);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", color * intensity);
        return mat;
    }
}
