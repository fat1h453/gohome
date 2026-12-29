// Namen für die Zahlencodes des Spiels. Die Werte stehen in Spielständen und dürfen sich nicht ändern.
public sealed partial class Fernlicht
{
    // Spielzustand (state)
    const int StateEditor = 0; // Figureneditor vor dem Start
    const int StatePlaying = 1; // Spiel läuft
    const int StatePaused = 2; // Pause oder Debug-Menü
    const int StateCrash = 4; // Absturzsequenz
    const int StateEnding = 5; // früher die Rettung durch das Shuttle, nicht mehr vergeben
    const int StateFinished = 6; // früher der Endbildschirm, nicht mehr vergeben
    const int StateDead = 7; // Todesbildschirm
    const int StateDying = 8; // Todessequenz
    const int StateRescue = 9; // der platzierte Seestern bringt die Figur zurück, siehe Fernlicht.RespawnStar.cs

    // Biome (biome, Zone)
    const int BiomeJungle = 0;
    const int BiomeAutumn = 1;
    const int BiomeDesert = 2;
    const int BiomeSnow = 3;
    const int BiomeWater = 4;

    // Tierarten (Animal.kind). Eigenschaften stehen in Fernlicht.Species.cs
    const int KindForest = 1; // Fuchs und Eichhörnchen
    const int KindBeetle = 2;
    const int KindWolf = 3;
    const int KindCrab = 4;
    const int KindFish = 5;
    const int KindGorilla = 6;
    const int KindLizard = 7;
    const int KindMonkey = 8;
    const int KindDog = 9; // Husky und Lawinenhund
    const int KindBear = 10; // Eisbär und Braunbär
    const int KindShark = 11;
    const int KindScorpion = 12;
    const int KindSnake = 13;
    const int KindDino = 14; // Feuer-Dino
    const int KindBird = 15; // Papagei und Vogel, siehe Fernlicht.Birds.cs
    const int KindWasp = 16; // Düsenwespe, siehe Fernlicht.Wasps.cs

    // Nachttiere, siehe Fernlicht.NightCreatures.cs
    const int KindBee = 17; // Biene, nur für das Eingraben, siehe Fernlicht.Burrow.cs
    const int KindKangaroo = 18; // Känguru mit dem Springseil, siehe Fernlicht.Kangaroo.cs
    const int KindOwl = 31; // Eule mit Gummifüßen
    const int KindSnail = 32; // Riesenschnecke auf vier Reifen
    const int KindYeti = 33; // Jeti auf dem Schwebebrett
    const int KindSquid = 34; // Königstintenfisch mit Monitor und Zepter

    // Questschritt (stage). 2 sowie 4 bis 6 stammen aus alten Spielständen und werden beim Laden zu 3.
    const int StageStart = 0;
    const int StageRopes = 1; // Seil gefunden, Bienenstachel fehlt
    const int StageGrapple = 3; // Greifhaken gebaut
    const int StageSuit = 7; // Schneeanzug aus der Kiste
    const int StageGlove = 8; // Schneeball-Handschuh vom Inuit
    const int StageRod = 9; // Angel von der Felsnadel geholt
    const int StageFish = 10; // Fisch gefangen
    const int StageRescue = 11; // Fisch abgegeben, danach zählt ending, siehe Core/Fernlicht.Ending.cs

    // Angebotene Aktion (action)
    const int ActionNone = 0;
    const int ActionRopeA = 1; // früher Seil aufheben, geht jetzt von selbst, siehe Player/Fernlicht.Stow.cs
    const int ActionRopeB = 2; // früher das zweite Seil, nicht mehr vergeben
    const int ActionCatchBee = 3;
    const int ActionTalk = 7;
    const int ActionDeliverFish = 9;
    const int ActionGrapple = 10;
    const int ActionStation = 11;
    const int ActionChest = 12;
    const int ActionGrappleReturn = 13; // Rückweg aus dem Wüstental auf eine Plattform
    const int ActionTakeRod = 15;
    const int ActionSave = 16; // Speicherknopf am Terminal, siehe World/Fernlicht.Terminal.cs
    const int ActionTakeBoots = 17; // früher Sprungstiefel aufheben, geht jetzt von selbst
    const int ActionSit = 18; // auf den freien Stuhl im Iglu setzen
    const int ActionNextLine = 19; // im Gespräch weiterblättern
    const int ActionFollow = 21; // Gorilla: Folgen ein und aus
    const int ActionTakeStar = 22; // platzierten Respawnkanister wieder aufheben
    const int ActionDragon = 23; // unbenutzt, seit ein Sprung auf den Erddrachen genügt. Die Nummer bleibt vergeben
}
