using System.Collections.Generic;
using UnityEngine;

// Sammelzeichnen: gleiche Weltobjekte gehen gemeinsam an die Grafikkarte statt einzeln.
public sealed partial class Fernlicht
{
    const int BatchSize = 500; // Objekte je Zeichenaufruf

    class Batch
    {
        public string id; // Modellname, beim Fernmodell mit "~"
        public Mesh mesh;
        public Material material;
        public bool shadow; // wirft Schatten
        public Batch far; // Stapel des Fernmodells oder null
        public int group = -1; // Größenregler, siehe World/Fernlicht.LandForms.cs
        public int visible; // Anzahl sichtbarer Objekte
        public int shading; // Anzahl Objekte im Schattenbild
        public Matrix4x4[] visibleAt = new Matrix4x4[BatchSize];
        public Matrix4x4[] shadingAt = new Matrix4x4[BatchSize];
    }

    readonly Dictionary<string, Batch> batches = new Dictionary<string, Batch>(); // nach Modellname

    /// <summary>Merkt ein festes Weltobjekt zum Zeichnen vor. distance ist der Abstand zur Kamera.</summary>
    void AddToBatch(Thing thing, float distance)
    {
        // Stationen und Verstecktes wechseln ihren Modellnamen, dann gilt der gemerkte Stapel nicht mehr
        if (!ReferenceEquals(thing.batchId, thing.id))
        {
            thing.batch = BatchOf(thing.id);
            thing.batchId = thing.id;
        }
        Batch near = thing.batch;
        if (!near.mesh)
            return;
        if (thing.matrix.m33 == 0)
            thing.matrix = Matrix4x4.TRS(
                new Vector3(thing.x, thing.y, thing.z),
                Rotation(thing.a, 0, 0),
                Vector3.one * thing.s
            );
        if (distance < 16 || InView(thing.x, thing.z, 11 * Max(1, thing.s)))
        {
            Batch batch = distance > Reach(cfg.lodDetail, LiteDetail) && near.far != null ? near.far : near;
            batch.visibleAt[batch.visible++] = Sized(near, thing.matrix);
            if (batch.visible == BatchSize)
                FlushVisible(batch);
        }
        if (shadowTurn && near.shadow && distance < Reach(cfg.seeShadow, LiteShadow))
        {
            // Im groben Schattenbild fällt die Vereinfachung schon früher nicht mehr auf
            Batch batch = distance > Reach(cfg.lodShadow, LiteShadowModel) && near.far != null ? near.far : near;
            batch.shadingAt[batch.shading++] = Sized(near, thing.matrix);
            if (batch.shading == BatchSize)
                FlushShading(batch);
        }
    }

    /// <summary>Sammelstapel eines Modells. Das Fernmodell heißt wie das Modell mit angehängtem "~".</summary>
    Batch BatchOf(string id)
    {
        if (batches.TryGetValue(id, out Batch batch))
            return batch;
        meshes.TryGetValue(id, out Mesh mesh);
        batch = new Batch
        {
            id = id,
            mesh = mesh,
            material = materials[IsPlant(id.TrimEnd('~')) ? 3 : 0],
            shadow = CastsShadow(id),
            group = ModelGroup(id),
        };
        if (meshes.ContainsKey(id + "~"))
            batch.far = BatchOf(id + "~");
        batches[id] = batch;
        return batch;
    }

    /// <summary>Prüft, ob ein Punkt samt Spielraum seitlich im Bild liegt.</summary>
    bool InView(float a, float c, float margin)
    {

        float ahead = Ahead(a, c),
            side = (a - cx) * Cos(ang) - (c - cz) * Sin(ang);
        if (Abs(side) < Max(0, ahead) * viewWidth + margin) return true;
        if (exposureCount==0) return false;
        float radius=Max(1,margin);
        Bounds column=new Bounds(new Vector3(a,cy,c),new Vector3(2*radius,50+2*radius,2*radius));
        for(int i=0;i<exposureCount;i++)
            if (GeometryUtility.TestPlanesAABB(exposures[i].planes,column)) return true;
        return false;
    }

    /// <summary>Zeichnet alle vorgemerkten Objekte.</summary>
    void FlushBatches()
    {
        foreach (Batch batch in batches.Values)
        {
            FlushVisible(batch);
            FlushShading(batch);
        }
    }

    void FlushVisible(Batch batch)
    {
        if (batch.visible == 0)
            return;
        Graphics.DrawMeshInstanced(
            batch.mesh,
            0,
            batch.material,
            batch.visibleAt,
            batch.visible,
            GlowBlock(batch.id),
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            0,
            viewCamera,
            UnityEngine.Rendering.LightProbeUsage.Off
        );
        for (int i=0;i<exposureCount;i++)
            Graphics.DrawMeshInstanced(batch.mesh,0,batch.material,batch.visibleAt,batch.visible,GlowBlock(batch.id),
                UnityEngine.Rendering.ShadowCastingMode.Off,false,0,exposures[i].eye,UnityEngine.Rendering.LightProbeUsage.Off);
        batch.visible = 0;
    }

    void FlushShading(Batch batch)
    {
        if (batch.shading == 0)
            return;
        depthPass.DrawMeshInstanced(batch.mesh, 0, caster, 0, batch.shadingAt, batch.shading);
        batch.shading = 0;
    }

    /// <summary>Diese Modelle werfen keinen Schatten.</summary>
    static bool CastsShadow(string id) =>
        id != "sky"
        && id != "sea"
        && id != "cloud"
        && id != "peak"
        && id != "coal"
        && id != "line"
        && id != "jetFlame"
        && id != "knuckleFlame"
        && !id.StartsWith("kitGlow", System.StringComparison.Ordinal)
        && !id.StartsWith("grass", System.StringComparison.Ordinal);
}
