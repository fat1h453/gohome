using UnityEngine;

// Gesichtsausdruck der Spielfigur. Vier Stufen je Geschlecht, die Modelle baut Blender/player_faces.py.
public sealed partial class Fernlicht
{
    const int FaceHealthy = 0,
        FaceHurt = 1,
        FaceWounded = 2,
        FaceCritical = 3;
    const float FaceMargin = .02f; // Erholung über die Schwelle hinaus, sonst flackert der Ausdruck an der Grenze

    // Modellnamen nach Geschlecht * 4 + Stufe
    static readonly string[] FaceModels =
    {
        "face00",
        "face01",
        "face02",
        "face03",
        "face10",
        "face11",
        "face12",
        "face13",
    };

    static readonly string[] SleepingFaces = { "face04", "face14" };

    int faceStage = FaceHealthy; // aktueller Ausdruck

    /// <summary>Stufe zu einem Lebensanteil. Bei vertauschten Schwellen gewinnt der schlimmere Ausdruck.</summary>
    int FaceStageAt(float share) =>
        share <= cfg.faceCritical ? FaceCritical
        : share <= cfg.faceWounded ? FaceWounded
        : share <= cfg.faceHurt ? FaceHurt
        : FaceHealthy;

    /// <summary>Wählt den Ausdruck. Schlechter wird er sofort, besser erst etwas über der Schwelle.</summary>
    void UpdateFace()
    {
        if (cfg.facePreview > .5f)
        {
            faceStage = Mathf.Clamp(
                Mathf.RoundToInt(cfg.facePreview) - 1,
                FaceHealthy,
                FaceCritical
            );
            return;
        }
        if (characterEditorOpen)
        {
            faceStage = FaceHealthy;
            return;
        }
        float share = life / Max(1, maxLife);
        int now = FaceStageAt(share);
        // Bei vollem Leben gilt der Spielraum nicht, damit auch eine Schwelle von 100 % noch zurückspringt
        int relaxed = share >= 1 ? now : FaceStageAt(share - FaceMargin);
        faceStage = now > faceStage ? now : Mathf.Min(faceStage, relaxed);
    }

    /// <summary>Beim Schlafenlegen fallen die Augen zu, siehe UI/Fernlicht.Farewell.cs.</summary>
    string FaceModel() =>
        SleepPart(.6f, .62f) > .5f
            ? SleepingFaces[characterGender]
            : FaceModels[characterGender * 4 + faceStage];
}
