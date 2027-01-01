using System.Collections.Generic;

// Regler zum Farbkreis (UI/Fernlicht.ColorPicker.cs), zum Dosenbündel (Rendering/Fernlicht.BotPaint.cs) und zum
// Lackierpinsel für die Haut (Rendering/Fernlicht.BotBrush.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float pickerSwatch = .74f; // Größe des kleinen Kreises in seinem Knopf
        public float pickerGrow = .18f; // Aufziehen zum großen Kreis (s)
        public float pickerSpeed = 1.2f; // Punkt mit Stick oder Steuerkreuz (Radien je Sekunde)
        public float pickerValueSpeed = .8f; // Helligkeit mit LB und RB (je Sekunde)
        public float pickerCommit = .25f; // Controller: so lange ruhen, dann wirkt die Farbe (s)
        public float pickerMinValue = .12f; // dunkelste wählbare Helligkeit
        public float canSpread = .2f; // Abstand der Dosen im Bündel
        public float brushTime = 1.8f; // Lackieren der Haut (s)
        public float brushStrokes = 3; // Striche über das Gesicht
        public float brushSwing = .24f; // halbe Länge eines Strichs
        public float brushSize = 1; // Pinsel und Eimer
        public float brushRetract = .22f; // so lange ziehen die Pinsel vom Gesicht weg, bevor der Arm geht (s)
        public float brushBack = .45f; // so weit
        public float brushClear = .06f; // Abstand der Borsten vor dem Gesicht beim Streichen
        public float bucketFront = .55f; // Abstand vor Bauchklappe und Würfel
        public float bucketOut = .62f; // Eimer neben dem Gesicht
        public float bucketDown = .55f; // Eimer unter dem Gesicht
        public float brushVolume = .9f;
        public float brushLength = 2.2f; // Stiel gestreckt, damit die Hand Abstand zum Gesicht hält
        public float brushAngle = 54; // Richtung des Arms beim Streichen, 0 = von vorne (Grad)
    }

    IEnumerable<Tool> ColorTools()
    {
        const string page = "Color Mix";
        yield return Cfg(page, nameof(Tuning.pickerSwatch), "Colour circle size", "x", .4f, 1);
        yield return Cfg(page, nameof(Tuning.pickerGrow), "Colour wheel opens in", "s", 0, 1);
        yield return Cfg(page, nameof(Tuning.pickerSpeed), "Stick speed on the wheel", "x", .2f, 4);
        yield return Cfg(page, nameof(Tuning.pickerValueSpeed), "Brightness speed (LB/RB)", "x", .1f, 3);
        yield return Cfg(page, nameof(Tuning.pickerCommit), "Controller applies after resting", "s", 0, 1);
        yield return Cfg(page, nameof(Tuning.pickerMinValue), "Darkest pickable brightness", "x", .02f, .5f);
        yield return Cfg(page, nameof(Tuning.canSpread), "Gap between spray cans", "", .05f, .5f);
        yield return Cfg(page, nameof(Tuning.brushTime), "Skin painting takes", "s", .6f, 4);
        yield return Cfg(page, nameof(Tuning.brushStrokes), "Brush strokes", "", 1, 8, whole: true);
        yield return Cfg(page, nameof(Tuning.brushSwing), "Stroke length", "", .05f, .6f);
        yield return Cfg(page, nameof(Tuning.brushSize), "Brush and bucket size", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.brushRetract), "Brushes leave the face", "s", .05f, 1);
        yield return Cfg(page, nameof(Tuning.brushBack), "Brushes pull back", "m", 0, 1);
        yield return Cfg(page, nameof(Tuning.brushClear), "Bristles before the face", "m", -.05f, .3f);
        yield return Cfg(page, nameof(Tuning.bucketFront), "Buckets before the face", "m", .2f, 1.2f);
        yield return Cfg(page, nameof(Tuning.bucketOut), "Buckets beside the face", "", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.bucketDown), "Buckets below the face", "", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.brushLength), "Brush length", "x", 1, 3.5f);
        yield return Cfg(page, nameof(Tuning.brushAngle), "Brush comes from the side", "°", 0, 100);
        yield return Cfg(page, nameof(Tuning.brushVolume), "Brush volume", "x", 0, 2);
    }
}
