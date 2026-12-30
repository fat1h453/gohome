using UnityEngine;

// Datentypen der Spielwelt.
public sealed partial class Fernlicht
{
    class Thing
    {
        public string id; // Modellname
        public float x; // Position
        public float y;
        public float z;
        public float s; // Größe oder Lichtstärke
        public float a; // Drehung
        public float r; // Radius
        public float top; // Oberkante des Hindernisses
        public float rx; // halbe Breite
        public float rz; // halbe Tiefe
        public float ca; // Kosinus der Drehung
        public float sa; // Sinus der Drehung
        public Matrix4x4 matrix; // Lage fester Objekte, wird beim ersten Zeichnen berechnet
        public Batch batch; // gemerkter Stapel, siehe AddToBatch
        public string batchId; // Modellname, für den er gilt
        public int fineFlight; // Flug, in dem er schon in voller Stufe zu sehen war, siehe HighView
    }

    class Animal
    {
        public string id; // Modell- und Klangname
        public float x; // Position
        public float y;
        public float z;
        public float ox; // Heimatplatz
        public float oz; // Heimatplatz
        public float dir; // Blickrichtung
        public float life; // höchste Lebenspunkte
        public float health; // Lebenspunkte
        public float timer; // Zeit bis zum nächsten Angriff
        public float flash; // Restzeit der Treffermarkierung
        public float voice; // Zeit bis zum nächsten Laut
        public float wind; // Restzeit des Ausholens vor dem Biss
        public float phase; // zufälliger Zeitversatz
        public float stride; // Schrittphase
        public Thing punchTree, punchSkip; // Känguru: Baum zum Boxen, unerreichbarer Baum
        public bool boxing; // Känguru steht und boxt
        public float boxClock, boxStuck;
        public float pace; // Lauftempo 0 bis 1
        public float slope; // Neigung am Hang
        public float windSpan; // Gesamtdauer des Ausholens
        public float recovery; // Pause nach dem Angriff
        public float death; // Restzeit der Sterbeanimation
        public float respawn; // Zeit bis zur Wiederkehr
        public float breathTimer; // Zeit bis zur nächsten Atemwolke
        public int kind; // Tierart, siehe Kind-Konstanten
        public bool angry; // greift an
        public float alert; // Restzeit des Warnzeichens, wenn das Tier die Spielfigur bemerkt
        public float climb; // Wespe: zusätzliche Flughöhe über Hindernissen
        public float circling; // Wespe: Drehsinn beim Umkreisen, 1 oder -1
        public Mood mood; // Körpersprache friedlicher Tiere, siehe Fernlicht.JunglePeace.cs
        public float siegeLag; // Wolf am Iglu: so lange kommt er schon nicht voran (s), siehe Fernlicht.WolfSiege.cs
        public float slot; // Platz im Halbkreis vor der Figur (rad)
        public float moodClock; // Zeit in der Folge der Gesten
        public bool arrived; // steht an seinem Platz
        public float blocked, // Freund kommt so lange nicht voran (s)
            detour, // Rest des Umwegs um ein Hindernis (s)
            walkX, // Ort beim letzten Schritt
            walkZ;
        public int detours; // Zahl der Umwege, die Seite wechselt jedes Mal
        public float glad; // Rest der Freude über die vorbeilaufende Figur (s), siehe Fernlicht.PassingJoy.cs
        public float gladSpan;
        public float gladRest; // Pause bis zur nächsten Freude
        public bool gladSeen; // hat die Figur bemerkt und sich schon gefreut
        public Dart dart; // Takt der Eidechsen, siehe Fernlicht.LizardDarts.cs
        public float hunt; // Rest der Jagd nach einem Angriff (s), siehe Fernlicht.Pursuit.cs
        public bool rising; // bohrt sich gerade nach oben, siehe Fernlicht.Burrow.cs
        public float swerve; // Ausweichwinkel auf der Flucht (rad), Fisch: Stelle seiner Bahn beim Auftauchen

        // Klettern und Schwingen der Affen, siehe Fernlicht.TreeLife.cs
        public int play;
        public float playTime; // Zeit im laufenden Abschnitt
        public float playSpan; // Dauer des Hängens
        public float playPause; // Zeit bis zum nächsten Klettern
        public float playUp; // Höhe am Stamm (m)
        public float playTurn; // Seite des Stamms (rad)
        public float playRope; // Länge der Liane (m)
        public Vine vine; // Affe: seine Liane, siehe Fernlicht.Vines.cs
        public Thing playTree;
        public Thing playNext;
        public Vector3 playFrom;
        public Vector3 playTo;
        public Vector3 playPivot; // hier hängt die Liane
        public bool looted; // hat seine Beute schon verloren, siehe Fernlicht.Drops.cs

        // Sprung des Gorillas, siehe Fernlicht.GorillaLeap.cs
        public float leapWarn; // Restzeit des Duckens vor dem Absprung
        public float leapWarnSpan;
        public float leapSpan; // Dauer des Flugs, 0 = am Boden
        public float leapTime; // vergangene Flugzeit
        public float leapHeight; // Höhe des Bogens
        public float leapPause; // Zeit bis zum nächsten Sprung
        public float leapRest; // kurze Starre nach der Landung
        public Vector3 leapFrom;
        public Vector3 leapTo;
        public Animal leapFoe; // Begleiter: Dieses Tier trifft er bei der Landung
        public float stuck; // Wespe: Zeit, seit der sie an einem Hindernis festhängt
        public float kick; // Känguru: Zeit im laufenden Tritt, 0 = keiner, siehe Fernlicht.Kangaroo.cs
        public bool flat; // von der Riesenschnecke überfahren, siehe Fernlicht.NightCreatures.cs
        public NightState night; // nur bei Nachttieren, siehe Fernlicht.NightCreatures.cs

        // Sichtbarer Angriff, siehe Fernlicht.Blows.cs
        public float blow = BlowOver; // Zeit gegenüber dem Biss (s), negativ = davor
        public float aim; // Fisch: Anteil der Drehung zur Spielfigur
        public BlowPose look;

        // Glättung zwischen zwei Simulationsschritten, siehe Fernlicht.Smoothing.cs
        public Vector3 before;
        public Vector3 now;
        public Vector3 shown;
        public float beforeDir;
        public float nowDir;
        public float shownDir;
        public Stance beforeStance;
        public Stance nowStance;
        public Stance shownStance;
    }

    class AnimalTuning
    {
        public string id; // Kennung
        public string label; // Name im Debug-Menü
        public float damage; // Schaden
        public float hp; // Lebenspunkte
        public float nightDamage = 1.55f; // Schadensfaktor bei Nacht
        public float nightHp = 1f; // Lebensfaktor bei Nacht
        public float respawn; // eigene Sekunden bis zur Wiederkehr, 0 = allgemeine Zeit der Seite Wildlife
        public float dropDay = -1; // eigene Drop-Wahrscheinlichkeit des Seesterns am Tag (%), -1 = Seite Respawn Item
        public float dropNight = -1; // dasselbe bei Nacht
        public float hours; // nur Biom-Bosse: 0 = nachts, 1 = tagsüber, 2 = zu jeder Zeit
        public float glow = 1; // Faktor auf den Abstand, ab dem Augen und Leuchtmuster leuchten
        public float defaultDamage; // Vorgabe für den Reset
        public float defaultHp; // Vorgabe für den Reset

        public AnimalTuning(string id, string label, float damage, float hp)
        {
            this.id = id;
            this.label = label;
            this.damage = damage;
            this.hp = hp;
            defaultDamage = damage;
            defaultHp = hp;
        }
    }

    class Particle
    {
        public float x; // Position
        public float y;
        public float z;
        public float u; // Geschwindigkeit
        public float v;
        public float w;
        public float ttl; // Restlebensdauer
        public float size; // Größe
        public string id; // Modellname
    }
}
