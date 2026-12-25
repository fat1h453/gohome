using UnityEngine;

// Partikel und Atemdunst.
public sealed partial class Fernlicht
{
    Mesh breathQuad;
    Material breathMaterial;
    MaterialPropertyBlock breathProperties;

    /// <summary>Stößt Partikel an einem Punkt aus.</summary>
    void Burst(float a, float b, float c, string id, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            f.id = id;
            f.x = a;
            f.y = b;
            f.z = c;
            f.ttl = Rand(.47f, 1.12f);
            f.u = Rand(-2.61f, 2.61f);
            f.v = Rand(.92f, 4.71f);
            f.w = Rand(-2.61f, 2.61f);
            f.size = size * Rand(.52f, 1.14f);
        }
    }

    /// <summary>Luftblasen an einer Heilstation.</summary>
    void SpawnAirBubbles(Thing canister)
    {
        for (int i = 0; i < 2; i++)
        {
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            f.id = "airBubble";
            f.x = canister.x + Rand(-.28f, .28f);
            f.y = canister.y + 1.13f + Rand(0, .24f);
            f.z = canister.z + Rand(-.28f, .28f);
            f.ttl = Rand(1.05f, 1.62f);
            f.u = Rand(-.13f, .13f);
            f.v = Rand(.46f, .77f);
            f.w = Rand(-.13f, .13f);
            f.size = Rand(.038f, .072f);
        }
    }

    /// <summary>Atemwolke vor einem Mund.</summary>
    void SpawnBreath(float a, float b, float c, float heading, float scale)
    {
        for (int i = 0; i < 2; i++)
        {
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            f.id = "breath";
            float spread = Rand(-.075f, .075f);
            f.x = a + Sin(heading) * .11f + Cos(heading) * spread;
            f.y = b + Rand(-.025f, .035f);
            f.z = c + Cos(heading) * .11f - Sin(heading) * spread;
            f.ttl = Rand(1.05f, 1.42f);
            f.u = Sin(heading) * Rand(.22f, .43f) + Rand(-.045f, .045f);
            f.v = Rand(.17f, .31f);
            f.w = Cos(heading) * Rand(.22f, .43f) + Rand(-.045f, .045f);
            f.size = scale * Rand(.72f, 1.05f);
        }
    }

    /// <summary>Zeichnet eine Atemwolke.</summary>
    void DrawBreath(Particle f)
    {
        if (breathQuad == null || breathMaterial == null)
            return;
        float opacity = Mathf.Min(1f, f.ttl * 1.35f);
        breathProperties.Clear();
        breathProperties.SetFloat("_Opacity", opacity);
        float width = f.size * (1.15f + .2f * Sin(clock * 2.7f + f.x));
        Matrix4x4 matrix = Matrix4x4.TRS(
            new Vector3(f.x, f.y, f.z),
            viewCamera.transform.rotation,
            new Vector3(width, f.size, 1)
        );
        Graphics.DrawMesh(
            breathQuad,
            matrix,
            breathMaterial,
            0,
            viewCamera,
            0,
            breathProperties,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }

    /// <summary>Bereitet Modell und Material für Atemwolken vor.</summary>
    void InitializeBreathRenderer()
    {
        breathQuad = new Mesh { name = "Breath mist billboard" };
        breathQuad.vertices = new Vector3[]
        {
            new Vector3(-.5f, -.5f, 0),
            new Vector3(.5f, -.5f, 0),
            new Vector3(.5f, .5f, 0),
            new Vector3(-.5f, .5f, 0),
        };
        breathQuad.uv = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(1, 0),
            new Vector2(1, 1),
            new Vector2(0, 1),
        };
        breathQuad.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
        breathQuad.RecalculateBounds();
        breathQuad.UploadMeshData(true);
        Shader shader = Resources.Load<Shader>("Breath");
        if (shader == null)
            shader = Shader.Find("Fernlicht/Breath");
        if (shader != null)
        {
            breathMaterial = new Material(shader);
            breathMaterial.SetColor("_Tint", new Color(.78f, .88f, 1f, .5f));
            breathMaterial.renderQueue = 3000;
        }
        breathProperties = new MaterialPropertyBlock();
    }
}
