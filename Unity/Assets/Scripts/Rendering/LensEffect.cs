using UnityEngine;

/// <summary>Wendet die Bildschirmeffekte auf das fertige Kamerabild an. Sitzt auf der Spielkamera.</summary>
[ExecuteAlways]
public sealed class LensEffect : MonoBehaviour
{
    public Material material;

    void OnRenderImage(RenderTexture source, RenderTexture target)
    {
        if (material)
            Graphics.Blit(source, target, material);
        else
            Graphics.Blit(source, target);
    }
}
