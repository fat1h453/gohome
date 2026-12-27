using System.Collections.Generic;

// Ob über einem Gegenstand der Hinweis auf die Taste ("E") erscheint. Auf der Debug-Seite Texts hat jede Kategorie mit
// solchen Hinweisen ihren eigenen Schalter. Die Aktion selbst bleibt auch ohne Hinweis möglich.
public sealed partial class Fernlicht
{
    /// <summary>Ist der Hinweis für die gerade angebotene Aktion eingeschaltet?</summary>
    bool HintShown(int choice) =>
        choice switch
        {
            ActionFling or ActionFollow => cfg.hintPlayer,
            ActionTalk or ActionDeliverFish => cfg.hintInuit,
            ActionSit or ActionNextLine => cfg.hintIgloo,
            ActionCatchBee or ActionChest or ActionFish or ActionTakeRod => cfg.hintFinds,
            ActionTakeStar => cfg.hintStar,
            ActionDragon => cfg.hintDragon,
            ActionStation => cfg.hintStation,
            ActionGrapple or ActionGrappleReturn => cfg.hintGrapple,
            _ => 1,
        } > .5f;

    /// <summary>Schalter der Kategorien, group ist die Gruppe auf der Seite Texts.</summary>
    IEnumerable<Tool> HintTools()
    {
        (string group, string field, string label)[] rows =
        {
            (TextPlayer, nameof(Tuning.hintPlayer), "Show key: gorilla and boulder"),
            (TextInuit, nameof(Tuning.hintInuit), "Show key: talk to the Inuit"),
            (TextIgloo, nameof(Tuning.hintIgloo), "Show key: chair and dialogue"),
            (TextFeedback, nameof(Tuning.hintFinds), "Show key: chest, rod, fish, bee"),
            (TextStar, nameof(Tuning.hintStar), "Show key: pick up the item"),
            (TextTerminal, nameof(Tuning.hintTerminal), "Show hint: save button"),
            (TextStation, nameof(Tuning.hintStation), "Show key: breathing canister"),
            (TextHud, nameof(Tuning.hintGrapple), "Show key: grapple"),
        };
        foreach (var (group, field, label) in rows)
        {
            Tool tool = Cfg(PageTexts, field, label, "", 0, 1, whole: true);
            tool.group = group;
            yield return tool;
        }
    }
}
