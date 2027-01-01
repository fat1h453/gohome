using UnityEngine;

// Automatisch aus den Radpositionen der Blender-Modelle erzeugt.
public sealed partial class Fernlicht
{
    static readonly System.Collections.Generic.Dictionary<string, Vector4[]> AxleMap = new System.Collections.Generic.Dictionary<string, Vector4[]>
    {
        ["sportCar"] = new Vector4[] { new Vector4(-0.84f, 0.36f, 1.3f, 0.36f), new Vector4(-0.84f, 0.36f, -1.25f, 0.36f), new Vector4(0.84f, 0.36f, 1.3f, 0.36f), new Vector4(0.84f, 0.36f, -1.25f, 0.36f) },
        ["superCar"] = new Vector4[] { new Vector4(-0.84f, 0.36f, 1.3f, 0.36f), new Vector4(-0.84f, 0.36f, -1.25f, 0.36f), new Vector4(0.84f, 0.36f, 1.3f, 0.36f), new Vector4(0.84f, 0.36f, -1.25f, 0.36f) },
        ["luxCar"] = new Vector4[] { new Vector4(-0.84f, 0.36f, 1.3f, 0.36f), new Vector4(-0.84f, 0.36f, -1.25f, 0.36f), new Vector4(0.84f, 0.36f, 1.3f, 0.36f), new Vector4(0.84f, 0.36f, -1.25f, 0.36f) },
        ["littleCar"] = new Vector4[] { new Vector4(-0.82f, 0.386f, 1.16f, 0.386f), new Vector4(-0.82f, 0.386f, -1.16f, 0.386f), new Vector4(0.82f, 0.386f, 1.16f, 0.386f), new Vector4(0.82f, 0.386f, -1.16f, 0.386f) },
        ["towCar"] = new Vector4[] { new Vector4(-0.8f, 0.31f, 1.15f, 0.31f), new Vector4(0.8f, 0.31f, 1.15f, 0.31f), new Vector4(-0.8f, 0.31f, -1.15f, 0.31f), new Vector4(0.8f, 0.31f, -1.15f, 0.31f) },
        ["bigRig"] = new Vector4[] { new Vector4(-1f, 0.53f, 2f, 0.53f), new Vector4(-1f, 0.53f, -1.45f, 0.53f), new Vector4(-1f, 0.53f, -2.45f, 0.53f), new Vector4(1f, 0.53f, 2f, 0.53f), new Vector4(1f, 0.53f, -1.45f, 0.53f), new Vector4(1f, 0.53f, -2.45f, 0.53f) },
        ["junkCar"] = new Vector4[] { new Vector4(-0.8f, 0.31f, 1.15f, 0.31f), new Vector4(0.8f, 0.31f, 1.15f, 0.31f), new Vector4(-0.8f, 0.31f, -1.15f, 0.31f) },
        ["junkVan"] = new Vector4[] { new Vector4(-0.8f, 0.35f, 1.25f, 0.35f), new Vector4(0.8f, 0.35f, 1.25f, 0.35f), new Vector4(-0.8f, 0.35f, -1.2f, 0.35f), new Vector4(0.8f, 0.35f, -1.2f, 0.35f) },
        ["motorBike"] = new Vector4[] { new Vector4(0f, 0.345f, 0.8f, 0.345f), new Vector4(0f, 0.345f, -0.8f, 0.345f) },
        ["rideToy"] = new Vector4[] { new Vector4(-0.196f, 0.118f, 0.295f, 0.118f), new Vector4(-0.196f, 0.118f, -0.295f, 0.118f), new Vector4(0.196f, 0.118f, 0.295f, 0.118f), new Vector4(0.196f, 0.118f, -0.295f, 0.118f) },
        ["junkPlane"] = new Vector4[] { new Vector4(-0.64f, 0.24f, 0.82f, 0.24f), new Vector4(0.64f, 0.24f, 0.82f, 0.24f) },
        ["jetPlane"] = new Vector4[] { new Vector4(-0.62f, 0.2f, 0.5f, 0.2f), new Vector4(0.62f, 0.2f, 0.5f, 0.2f), new Vector4(0f, 0.17f, 1.55f, 0.17f) },
        ["craneBase"] = new Vector4[] { new Vector4(-1.05f, 0.5f, -2.4f, 0.5f), new Vector4(-1.05f, 0.5f, -1.3f, 0.5f), new Vector4(-1.05f, 0.5f, 1.4f, 0.5f), new Vector4(-1.05f, 0.5f, 2.5f, 0.5f), new Vector4(1.05f, 0.5f, -2.4f, 0.5f), new Vector4(1.05f, 0.5f, -1.3f, 0.5f), new Vector4(1.05f, 0.5f, 1.4f, 0.5f), new Vector4(1.05f, 0.5f, 2.5f, 0.5f) },
        ["luxLimo"] = new Vector4[] { new Vector4(-0.84f, 0.36f, 2.32f, 0.36f), new Vector4(-0.84f, 0.36f, -2.36f, 0.36f), new Vector4(0.84f, 0.36f, 2.32f, 0.36f), new Vector4(0.84f, 0.36f, -2.36f, 0.36f) },
        ["waiterCar"] = new Vector4[] { new Vector4(-0.8f, 0.37f, 1.18f, 0.37f), new Vector4(-0.8f, 0.37f, -1.18f, 0.37f), new Vector4(0.8f, 0.37f, 1.18f, 0.37f), new Vector4(0.8f, 0.37f, -1.18f, 0.37f) },
        ["policeCar"] = new Vector4[] { new Vector4(-0.84f, 0.37f, 1.26f, 0.37f), new Vector4(-0.84f, 0.37f, -1.26f, 0.37f), new Vector4(0.84f, 0.37f, 1.26f, 0.37f), new Vector4(0.84f, 0.37f, -1.26f, 0.37f) },
        ["policeVan"] = new Vector4[] { new Vector4(-0.94f, 0.42f, 1.42f, 0.42f), new Vector4(-0.94f, 0.42f, -1.42f, 0.42f), new Vector4(0.94f, 0.42f, 1.42f, 0.42f), new Vector4(0.94f, 0.42f, -1.42f, 0.42f) },
        ["airliner"] = new Vector4[] { new Vector4(-0.86f, 0.27f, -0.22f, 0.27f), new Vector4(-0.07f, 0.22f, 2.25f, 0.22f), new Vector4(0.86f, 0.27f, -0.22f, 0.27f), new Vector4(0.07f, 0.22f, 2.25f, 0.22f) },
    };
}
