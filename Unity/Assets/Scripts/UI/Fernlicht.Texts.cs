using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Alle sichtbaren Texte des Spiels an einer Stelle. Bearbeitet werden sie im Debug-Menü auf der Seite Texts.
// Ein neuer Text braucht eine Zeile in textTable, gelesen wird er mit Txt("schlüssel"). Eigene Texte liegen in
// PlayerPrefs unter fernlicht.text.<schlüssel> und bleiben auch nach "Restart game" erhalten.
// Nicht enthalten sind die Texte des Debug-Menüs selbst, Tastennamen, Zahlen und Einheiten der Regler.
public sealed partial class Fernlicht
{
    /// <summary>Ein Text mit Vorgabe, gespeicherter und aktueller Fassung.</summary>
    class TextEntry
    {
        public readonly string key;
        public readonly string group; // Gruppe auf der Seite Texts
        public readonly string label; // Beschreibung im Debug-Menü
        public readonly string standard; // Vorgabe
        public readonly string control; // Name des Textfelds
        public string saved; // gespeicherte Fassung
        public bool broken; // ein Platzhalter stimmt nicht, gezeigt wird die Vorgabe
        string text;
        object[] lastValues; // zuletzt eingesetzte Werte und ihr Ergebnis
        string lastResult;

        public TextEntry(string key, string group, string label, string standard)
        {
            this.key = key;
            this.group = group;
            this.label = label;
            this.standard = standard;
            control = TextControl + key;
            saved = PlayerPrefs.GetString(PrefKey, standard);
            Text = saved;
        }

        public string PrefKey => "fernlicht.text." + key;

        /// <summary>Weicht von der gespeicherten Fassung ab und gilt nur bis zum Beenden.</summary>
        public bool Changed => text != saved;

        /// <summary>Weicht von der Vorgabe ab.</summary>
        public bool Own => text != standard;

        public string Text
        {
            get => text;
            set
            {
                text = value;
                lastResult = null;
                broken = false;
                // Probe mit Beispielwerten, damit ein Tippfehler schon beim Bearbeiten auffällt
                if (Own && standard.Contains("{0"))
                    broken = TryFill(text, sampleValues) == null;
            }
        }

        /// <summary>Text mit eingesetzten Werten. Bei einem fehlerhaften Platzhalter gilt die Vorgabe.</summary>
        public string Fill(object[] values)
        {
            if (lastResult != null && Same(values))
                return lastResult;
            string result = broken ? null : TryFill(text, values);
            if (result == null)
            {
                broken = true;
                result = string.Format(CultureInfo.InvariantCulture, standard, values);
            }
            lastValues = values;
            return lastResult = result;
        }

        bool Same(object[] values)
        {
            if (lastValues.Length != values.Length)
                return false;
            for (int i = 0; i < values.Length; i++)
                if (!Equals(lastValues[i], values[i]))
                    return false;
            return true;
        }

        static string TryFill(string form, object[] values)
        {
            try
            {
                string result = string.Format(CultureInfo.InvariantCulture, form, values);
                return result.Length > 2000 ? null : result; // "{0,99999}" ist auch ein Tippfehler
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }

    const string TextControl = "text:"; // Anfang der Namen aller Textfelder
    static readonly object[] sampleValues = { 1, 1 }; // mehr als zwei Werte setzt kein Text ein

    const string TextEnd = "End screens",
        TextPlayer = "Player",
        TextInuit = "Inuit",
        TextIgloo = "Igloo",
        TextFeedback = "Feedback",
        TextStar = "Respawn item",
        TextStation = "Breathing canisters",
        TextTerminal = "Terminal",
        TextHud = "HUD",
        TextStats = "V-tistics",
        TextMenus = "Menus",
        TextOptions = "Options",
        TextControls = "Controls",
        TextLook = "Character",
        TextHints = "Key hints",
        TextTouch = "Touch";

    /// <summary>Gruppen in der Reihenfolge der Schaltflächen auf der Seite Texts.</summary>
    static readonly string[] textGroups =
    {
        TextEnd,
        TextPlayer,
        TextInuit,
        TextIgloo,
        TextFeedback,
        TextStar,
        TextStation,
        TextTerminal,
        TextHud,
        TextStats,
        TextMenus,
        TextOptions,
        TextControls,
        TextLook,
        TextHints,
        TextTouch,
    };

    // Schlüssel, Gruppe, Beschreibung, Vorgabe. {0} und {1} stehen für eingesetzte Werte.
    static readonly (string key, string group, string label, string text)[] textTable =
    {
        ("result.dead", TextEnd, "Death: title", "You died"),
        ("result.deadNote", TextEnd, "Death: message", "Your adventure ends here. Try again?"),
        ("result.restart", TextEnd, "Death: button", "Restart game"),
        ("result.loading", TextEnd, "Death: loading the last save", "Loading last save"),
        ("result.quit", TextEnd, "Quit button", "Quit game"),
        // Sätze der Spielfigur
        ("say.mayday", TextPlayer, "During the crash", "Mayday! Both engines\nare out!"),
        ("say.awake", TextPlayer, "After the crash", "I... I made it."),
        ("say.grapple", TextPlayer, "Grapple built", "That should hold."),
        ("say.warm", TextPlayer, "Warm (unused)", "Warm at last."),
        ("say.fire", TextPlayer, "Fire (unused)", "A moment by the fire..."),
        ("say.shade", TextPlayer, "Shade (unused)", "My own patch of shade."),
        (
            "say.boulder",
            TextPlayer,
            "Gorilla under the boulder",
            "He is stuck under that boulder! I have to get it off him somehow."
        ),
        (
            "say.needRod",
            TextPlayer,
            "Boulder, without the rod",
            "That boulder is far too heavy for my hands."
        ),
        ("say.thanks", TextPlayer, "Animals say thank you", "They are thanking me! All of them!"),
        ("say.greeting", TextPlayer, "Animals say hello", "Hello, my friends!"),
        (
            "feedback.follow",
            TextPlayer,
            "Gorilla follows",
            "Come along, big one! Press {0} again to send him home."
        ),
        (
            "feedback.stay",
            TextPlayer,
            "Gorilla goes home",
            "Go home to your banana tree. I will find you there."
        ),
        (
            "feedback.air",
            TextStation,
            "At a breathing station",
            "The air is filtered here. I can breathe again."
        ),
        // Gespräch mit dem Inuit und Funk
        (
            "inuit.noSuit",
            TextInuit,
            "Without snow suit",
            "You will freeze out here! Find a snow suit in the desert first."
        ),
        (
            "inuit.glove",
            TextInuit,
            "Gives the glove",
            "I need a fish for my soup. Here, take this snowball glove. Maybe it will help."
        ),
        ("inuit.waiting", TextInuit, "Still waiting", "I still need a fish for my soup."),
        (
            "inuit.thanks",
            TextInuit,
            "Gets the fish",
            "What a fish! Come inside, soup for two. I'll go ahead."
        ),
        (
            "inuit.invite",
            TextInuit,
            "Waits in the igloo",
            "Take the empty chair. The soup is getting cold!"
        ),
        (
            "inuit.reminder",
            TextInuit,
            "After the talk",
            "The jungle needs you. Take your fishing rod with you!"
        ),
        (
            "inuit.friend",
            TextInuit,
            "After the rescue",
            "The howling has stopped. You did well, my friend."
        ),
        ("inuit.sleep", TextInuit, "Asleep in the igloo", "zZzZzZz"),
        ("inuit.fish", TextInuit, "Soup (unused)", "I need a fish for my soup."),
        // Gespräch im Iglu, abwechselnd Inuit und Spielfigur. Eine leere Zeile entfällt.
        (
            "visit.1",
            TextIgloo,
            "1  Inuit",
            "Sit down! Six legs, that chair. Four always wobble on ice."
        ),
        (
            "visit.2",
            TextIgloo,
            "2  Player",
            "It is so warm in here. And that soup smells wonderful."
        ),
        ("visit.3", TextIgloo, "3  Inuit", "That is your fish. Eat, you earned half of it."),
        ("visit.4", TextIgloo, "4  Player", "Thank you. I just want to find my way home."),
        (
            "visit.5",
            TextIgloo,
            "5  Inuit",
            "Listen first. Last night my radio crackled. No voice. Only howling, from the jungle."
        ),
        ("visit.6", TextIgloo, "6  Player", "The jungle? That is where I crashed."),
        (
            "visit.7",
            TextIgloo,
            "7  Inuit",
            "Then the ground shook. My soup jumped right out of its bowl."
        ),
        ("visit.8", TextIgloo, "8  Player", "What can shake the ground from so far away?"),
        (
            "visit.9",
            TextIgloo,
            "9  Inuit",
            "Something fell. Something big and round. And then the big one cried out. He never cries."
        ),
        ("visit.10", TextIgloo, "10  Player", "The gorilla? He threw me across half the jungle."),
        (
            "visit.11",
            TextIgloo,
            "11  Inuit",
            "Now he is afraid. And all the monkeys are calling for help."
        ),
        ("visit.12", TextIgloo, "12  Player", "Then I have to go back."),
        (
            "visit.13",
            TextIgloo,
            "13  Inuit",
            "Take your fishing rod. A good rod lifts more than fish."
        ),
        // Kommentare, die bisher nur als Stimme zu hören sind
        ("feedback.pain", TextFeedback, "Hit (voice)", "Ouch! That hurts!"),
        ("feedback.cold", TextFeedback, "Freezing (voice)", "I'm freezing!"),
        ("feedback.hot", TextFeedback, "Too hot (voice)", "It's way too hot here!"),
        ("feedback.healed", TextFeedback, "Fully healed (voice)", "I'm feeling great again!"),
        (
            "feedback.dusk",
            TextFeedback,
            "Nightfall (voice)",
            "It's getting dark. The animals are waking up."
        ),
        ("feedback.dawn", TextFeedback, "Morning (voice)", "The sun is back. That feels better."),
        ("feedback.rope", TextFeedback, "Rope found (voice)", "This will come in handy."),
        ("feedback.bee", TextFeedback, "Bee loses her sting (voice)", "Got you! Fly home, you'll grow a new one."),
        ("feedback.sting", TextFeedback, "Sting picked up (voice)", "A sting like a hook. Perfect with a rope."),
        (
            "feedback.squid",
            TextFeedback,
            "King squid defeated",
            "A frozen banana? The gorilla would love that."
        ),
        ("feedback.banana", TextFeedback, "Ice banana taken", "I'll bring it to the gorilla."),
        (
            "feedback.bananaEarly",
            TextFeedback,
            "Ice banana taken, gorilla not free yet",
            "I'll keep it for the gorilla."
        ),
        (
            "feedback.apeIce",
            TextFeedback,
            "Gorilla ate the ice banana",
            "Four arms! Now he can take on the yeti."
        ),
        (
            "feedback.apeBeaten",
            TextFeedback,
            "Gorilla lost against the yeti",
            "The yeti is too strong for him. He needs more power."
        ),
        ("feedback.yeti", TextFeedback, "Yeti defeated", "He dropped an antenna. In one piece!"),
        (
            "feedback.antenna",
            TextFeedback,
            "New antenna attached",
            "It's sending! Maybe someone out there hears me."
        ),
        (
            "feedback.bootsLocked",
            TextFeedback,
            "Jump boots inside the castle",
            "My jump boots don't work in here."
        ),
        (
            "feedback.gloveLocked",
            TextFeedback,
            "Snowball glove inside the castle",
            "No snowball glove in the castle. House rules."
        ),
        (
            "feedback.wrath",
            TextFeedback,
            "King or queen attacked",
            "Uh-oh. That was a royal mistake."
        ),
        (
            "feedback.snatched",
            TextFeedback,
            "Dragon grabs you in the air",
            "Not again! Where are you taking me?"
        ),
        (
            "feedback.inuitRides",
            TextFeedback,
            "Ice dragon attacks",
            "The Inuit! On an ice dragon! He's here to help!"
        ),
        (
            "feedback.drowned",
            TextFeedback,
            "Dragons drown",
            "Both dragons are gone... and where is the Inuit?"
        ),
        (
            "feedback.springs",
            TextFeedback,
            "Springs start to spin",
            "My boot springs are spinning! I steer like a boat now."
        ),
        (
            "feedback.swimming",
            TextFeedback,
            "Swimming without jump boots",
            "No springs, so I have to paddle."
        ),
        (
            "feedback.puffer",
            TextFeedback,
            "Giant pufferfish opens its mouth",
            "That is one big pufferfish. Wait... it's pulling me in!"
        ),
        ("feedback.pufferAgain", TextFeedback, "Next pufferfish", "Oh no. Not another one!"),
        (
            "feedback.insidePuffer",
            TextFeedback,
            "Inside the pufferfish",
            "I'm inside the fish... and it's the same water?!"
        ),
        (
            "feedback.pirates",
            TextFeedback,
            "Awake on the pirate ship",
            "Ugh, my head... Koala pirates?! I have to knock them overboard!"
        ),
        (
            "feedback.shipBurns",
            TextFeedback,
            "Ship burns",
            "The ship is burning! I have to jump over to the UFO!"
        ),
        ("feedback.net", TextFeedback, "Caught in the harpoon net", "Hey! Let me out of this net!"),
        ("feedback.warp", TextFeedback, "UFO speeds up", "Why is everything getting so faaast?"),
        (
            "feedback.caged",
            TextFeedback,
            "Rolled up in the net before the temple",
            "I can't move in this net!"
        ),
        (
            "feedback.torture",
            TextFeedback,
            "Gorillas reload in front of the temple",
            "Why are they reloading? And what is that cross for?!"
        ),
        ("feedback.pole", TextFeedback, "Tied to the X-pole", "They tied me to a spinning X?!"),
        (
            "feedback.sacrifice",
            TextFeedback,
            "Gorillas raise their harpoons",
            "Wait, wait! I'm no sacrifice!"
        ),
        (
            "feedback.kingStops",
            TextFeedback,
            "Gorilla king stops the sacrifice",
            "STOP! Harpoons down! I know this human."
        ),
        (
            "feedback.kingLeads",
            TextFeedback,
            "Gorilla king leads the way",
            "Come with me, all of you. I must show you something."
        ),
        (
            "feedback.kingWaits",
            TextFeedback,
            "Gorilla king waits in the hall",
            "Come closer, human. Look at this."
        ),
        (
            "feedback.portrait",
            TextFeedback,
            "Gorilla king shows the portrait",
            "Our brother under the giant rock. And who hurled it away?"
        ),
        (
            "feedback.legend",
            TextFeedback,
            "Gorillas recognise the player",
            "It is YOU! The legend with the fishing rod!"
        ),
        ("feedback.bowing", TextFeedback, "Gorillas bow", "I'm... a legend here?"),
        (
            "feedback.takeKey",
            TextFeedback,
            "Reminder: the king still holds out the UFO key",
            "He keeps holding out that key. I should go and take it."
        ),
        ("feedback.keyTaken", TextFeedback, "UFO key taken", "I have the key to the UFO!"),
        (
            "feedback.ufoKey",
            TextFeedback,
            "Gorilla king hands over the UFO",
            "The UFO is yours, legend. It flies wherever you wish."
        ),
        (
            "feedback.dome",
            TextFeedback,
            "UFO dome is open",
            "The glass dome is open at the top. I can jump right in!"
        ),
        ("feedback.toCastle", TextFeedback, "UFO takes off", "Up, up and away!"),
        (
            "feedback.jailed",
            TextFeedback,
            "Inuit in the ice cell",
            "The Inuit! What are they doing to him?!"
        ),
        (
            "feedback.castleAgain",
            TextFeedback,
            "Back at the wooden castle",
            "The wooden castle! I'm back."
        ),
        (
            "feedback.parked",
            TextFeedback,
            "UFO waits at the castle",
            "The UFO is still here. One jump and it takes me home."
        ),
        (
            "feedback.dragonBow",
            TextFeedback,
            "Dragon offers its back",
            "It bows down... I can jump onto its back!"
        ),
        (
            "feedback.raven",
            TextFeedback,
            "Raven apothecary",
            "Craaa! Stand by my reactor, traveller. It mends you in a blink."
        ),
        (
            "feedback.shove",
            TextFeedback,
            "King charges the magic push",
            "Uh-oh. His staff is glowing!"
        ),
        (
            "feedback.shoveShield",
            TextFeedback,
            "King charges, shield at hand",
            "His staff is glowing! Quick, aim the shield at him!"
        ),
        (
            "feedback.troll",
            TextFeedback,
            "Troll charges",
            "He's charging! He'd run straight into a tree like that..."
        ),
        (
            "feedback.shieldFalls",
            TextFeedback,
            "Troll drops the shield",
            "Lights out! And he dropped his shield."
        ),
        (
            "feedback.shield",
            TextFeedback,
            "Turtle shield taken",
            "A turtle?! Hold the zoom key to aim the shield."
        ),
        (
            "feedback.magnet",
            TextFeedback,
            "Magnet sticks to the shield",
            "A magnet! Aim the shield at dropped items to pull them in."
        ),
        (
            "feedback.hurl",
            TextFeedback,
            "King throws you into the UFO",
            "He's even angrier now... WAAAH!"
        ),
        ("feedback.ufoFalls", TextFeedback, "UFO crashes", "I can't steer this thing!"),
        (
            "feedback.ufoCrash",
            TextFeedback,
            "UFO stuck in the igloo",
            "The igloo still stands. The little inventor should see this magnet."
        ),
        (
            "feedback.magnetTuned",
            TextFeedback,
            "Magnet rebuilt",
            "He rebuilt the magnet! His screen shows what it can pull in."
        ),
        (
            "feedback.partsNeeded",
            TextFeedback,
            "Parts are missing",
            "I should aim the shield where these things come from."
        ),
        (
            "feedback.beakNeeded",
            TextFeedback,
            "The beak is missing",
            "One more symbol on his screen. That beak... an owl at night?"
        ),
        ("feedback.partFlake", TextFeedback, "Snowflake collected", "Snowflake collected"),
        ("feedback.partScrew", TextFeedback, "Beetle screw collected", "Beetle screw collected"),
        ("feedback.partClam", TextFeedback, "Smoking shell collected", "Smoking shell collected"),
        ("feedback.partBeak", TextFeedback, "Owl beak collected", "Owl beak collected"),
        ("feedback.partFalls", TextFeedback, "Animal drops a part", "It dropped something!"),
        (
            "feedback.partsAll",
            TextFeedback,
            "All three parts",
            "That's all three. Back to the inventor!"
        ),
        ("feedback.brew", TextFeedback, "Inventor mixes", "What is he mixing there?"),
        ("radio.0", TextFeedback, "City radio", "Gold is up, rust is down. Have a shiny day."),
        ("radio.1", TextFeedback, "City radio", "Chrome by Auteur. If you have to ask, keep driving."),
        ("radio.2", TextFeedback, "City radio", "The boulevard is flowing. Nobody here is in a hurry."),
        ("radio.3", TextFeedback, "City radio", "Breaking news: a parking spot just sold for nine million."),
        ("radio.4", TextFeedback, "City radio", "Tonight on the sky deck: tyre tasting. Black tie only."),
        ("radio.5", TextFeedback, "City radio", "Visitors, please admire the towers from the right lane."),
        ("story.lavaBurn", TextFeedback, "Lava burn", "The lava burns! I need the turtle shield."),
        ("butter.smooth", TextFeedback, "120 FPS gimmick", "Smooth as butter"),
        ("snob.0", TextFeedback, "Luxury car", "Is that rust? How vintage."),
        ("snob.1", TextFeedback, "Luxury car", "Do not breathe on the paint."),
        ("snob.2", TextFeedback, "Luxury car", "Deliveries use the back road."),
        ("pierrot.ask", TextFeedback, "Clown asks", "CLOWN: Just a few coins for fuel. I can do another trick."),
        ("pierrot.mock", TextFeedback, "Guests laugh", "GUEST: Look! He lost a wheel and still thinks he's worth a tip!"),
        ("pierrot.bow", TextFeedback, "Clown bows", "CLOWN: Yes, sir. The missing wheel always gets a laugh."),
        ("fuel.plead", TextFeedback, "Fountain: empty tank", "Please... just a sip. My tank is dry."),
        ("fuel.more", TextFeedback, "Fountain: another round", "Another round! Fill it to the brim!"),
        ("fuel.last", TextFeedback, "Fountain: engine stalling", "My engine's cutting out. Please, just a drop..."),
        ("fuel.laugh", TextFeedback, "Fountain: refusal", "Share it? We need it for the fountain!"),
        ("club.before", TextFeedback, "Skyline: before", "BEFORE"),
        ("club.after", TextFeedback, "Skyline: after", "AFTER"),
        ("club.album", TextFeedback, "Skyline: album", "FROM THE SCRAPYARD TO THE SKY"),
        ("club.same", TextFeedback, "Skyline: same", "BEFORE   /   STILL PERFECT"),
        ("club.goPad", TextFeedback, "Skyline: goPad", "Release RT, then accelerate to leave"),
        ("club.go", TextFeedback, "Skyline: go", "Release W, then accelerate to leave"),
        ("club.snob0", TextFeedback, "Skyline: snob0", "A scrap heap on a billboard? There goes the neighbourhood."),
        ("club.snob1", TextFeedback, "Skyline: snob1", "A wash cannot change your address."),
        ("club.welcome", TextFeedback, "Skyline: welcome", "Who let the scrapyard onto the guest list?"),
        ("club.girl", TextFeedback, "Skyline: girl", "I saw that photo. The dirt was daring. For someone like you."),
        ("club.take", TextFeedback, "Skyline: take", "Take the ice bucket"),
        ("club.toGirl", TextFeedback, "Skyline: toGirl", "Bring the champagne fuel to the pink car"),
        ("club.toBar", TextFeedback, "Skyline: toBar", "Pick up champagne fuel at the bar on the left"),
        ("club.give", TextFeedback, "Skyline: give", "Offer the bucket"),
        ("club.open", TextFeedback, "Skyline: open", "Pop the cork"),
        ("club.find", TextFeedback, "Skyline: find", "No drinks? Try the bar."),
        ("club.carry", TextFeedback, "Skyline: carry", "Keep it chilled. The pink car is waiting."),
        ("club.offer", TextFeedback, "Skyline: offer", "Well? Are you going to open it?"),
        ("club.pop", TextFeedback, "Skyline: pop", "Now THAT is premium!"),
        ("club.end", TextFeedback, "Skyline: end", "Such a lovely fairing under all that rust."),
        ("snob.3", TextFeedback, "Luxury car", "I was washed this morning. Twice."),
        ("snob.4", TextFeedback, "Luxury car", "What is THAT doing here?"),
        ("snob.5", TextFeedback, "Luxury car", "Hahaha! Look, it still moves!"),
        ("snob.6", TextFeedback, "Luxury car", "Did a scrapyard lose something?"),
        ("snob.7", TextFeedback, "Luxury car", "Is it... a costume? Surely a costume."),
        ("drone.curb", TextHud, "Roadside warning", "No stopping here. Move along or get lifted."),
        ("kid.0", TextFeedback, "City child, bike dirty", "Mummy, why is that bike crying rust?"),
        ("kid.1", TextFeedback, "City mother, bike dirty", "Do not stare, sweetheart. It might be contagious."),
        ("kid.2", TextFeedback, "City child, bike dirty", "Can we keep it? Please? It looks so sad!"),
        ("kid.3", TextFeedback, "City mother, bike dirty", "That is what happens if you skip your oil change."),
        ("kid.0c", TextFeedback, "City child, bike clean", "Mummy, it only has two wheels! Did it lose the others?"),
        ("kid.1c", TextFeedback, "City mother, bike clean", "Look, darling, how nicely that one polished itself."),
        ("kid.2c", TextFeedback, "City child, bike clean", "I want to jump like that one too!"),
        ("kid.3c", TextFeedback, "City mother, bike clean", "Lovely shine. Shame about the neighbourhood it comes from."),
        ("host.dirty0", TextFeedback, "Petrol attendant, bike dirty", "Not here. You are dripping on the marble."),
        ("host.dirty1", TextFeedback, "Petrol attendant, bike dirty", "We serve vehicles. Not... archaeology."),
        ("host.dirty2", TextFeedback, "Petrol attendant, bike dirty", "Shoo. The scrapyard has a puddle for you."),
        ("host.clean0", TextFeedback, "Petrol attendant, bike clean", "Good day. Two wheels? We do not stock half portions."),
        ("host.clean1", TextFeedback, "Petrol attendant, bike clean", "Clean, I admit. Reservations are taken for next spring."),
        ("host.clean2", TextFeedback, "Petrol attendant, bike clean", "Please do not lean on the pumps. They are gold."),
        ("girl.look", TextFeedback, "Rich girl looks the bike over", "Ugh. How... authentic."),
        ("girl.pet", TextFeedback, "Rich girl strokes the bike", "Hold still. I am only doing this once."),
        ("girl.after", TextFeedback, "Rich girl after the champagne", "Hm. Almost presentable."),
        ("girl.idle0", TextFeedback, "Rich girl", "Daddy owns the elevator."),
        ("girl.idle1", TextFeedback, "Rich girl", "I do not look. I am being looked at."),
        ("girl.idle2", TextFeedback, "Rich girl", "Is that dirt? Real dirt?"),
        ("party.guest0", TextFeedback, "Party guest", "Did the bouncer fall asleep?"),
        ("party.guest1", TextFeedback, "Party guest", "Darling, do not look. It is looking."),
        ("party.guest2", TextFeedback, "Party guest", "Premium unleaded only up here, I am afraid."),
        ("party.guest3", TextFeedback, "Party guest", "Two wheels at a black tie event. Bold."),
        ("drone.warn", TextHud, "Gold drone warns", "VIP parking. Unauthorised scrap will be removed."),
        ("drone.done", TextHud, "Gold drone done", "Back on the road, where you belong."),
        ("story.needShell", TextFeedback, "Lava entrance", "I need the turtle shield to ride the lava."),
        ("story.findRadio", TextFeedback, "Desert signal", "My antenna is gone. Look for the lava slide by the third desert ledge."),
        ("story.belly", TextFeedback, "Swallowed radio", "Something is blinking inside. Jump on the bulge!"),
        ("story.waitRadio", TextFeedback, "Radio found", "Signal sent. A rotor in the distance!"),
        ("story.clearSky", TextFeedback, "Pickup needs space", "Find open sky for the pickup."),
        ("story.queen", TextFeedback, "The audience", "Take the diamond to the queen's throne."),
        ("feedback.diamond", TextFeedback, "The diamond", "The diamond! Now I can free the Inuit."),
        (
            "feedback.honour",
            TextFeedback,
            "Gorillas bow at the temple gate",
            "They're all bowing... to me!"
        ),
        ("feedback.toHome", TextFeedback, "UFO takes off for home", "Take me home, little UFO!"),
        (
            "feedback.homeAgain",
            TextFeedback,
            "Back on the island",
            "Home island, sweet home island!"
        ),
        ("feedback.dragon", TextFeedback, "Dragon arrives", "Is that... a dragon in armor?"),
        (
            "feedback.realm",
            TextFeedback,
            "Arrival in the knight universe",
            "A castle. And foxes. This is not home."
        ),
        (
            "feedback.king",
            TextFeedback,
            "In front of the king and queen",
            "Your Majesties! I just want to go home."
        ),
        (
            "feedback.kangaroo",
            TextFeedback,
            "Kangaroo loot (voice)",
            "Out cold! Sorry, kangaroo. I need that jump rope more than you do."
        ),
        (
            "feedback.boots",
            TextFeedback,
            "Jump boots found (voice)",
            "Spring boots! If I jump again as I land, they push me off."
        ),
        ("feedback.suit", TextFeedback, "Suit found (voice)", "A snow suit!"),
        (
            "feedback.gorilla",
            TextFeedback,
            "Gorilla loot (voice)",
            "The gorilla dropped something!"
        ),
        ("feedback.rod", TextFeedback, "Rod found (voice)", "A fishing rod!"),
        (
            "feedback.rodBroken",
            TextFeedback,
            "Rod breaks after the boulder",
            "My rod! Snapped clean in two. It was worth it."
        ),
        (
            "feedback.frog",
            TextFeedback,
            "Frog bard in the castle",
            "A frog with a lute! He even croaks in tune."
        ),
        (
            "feedback.badger",
            TextFeedback,
            "Badger blacksmith in the castle",
            "A badger at the anvil. So this is where the swords come from."
        ),
        (
            "feedback.snail",
            TextFeedback,
            "Castle snail on the meadow",
            "That snail carries a whole castle on its back!"
        ),
        ("feedback.fish", TextFeedback, "Fish caught (voice)", "Got one!"),
        // Respawnkanister
        (
            "star.got",
            TextStar,
            "Received, {0} = key",
            "A respawn buddy! It helps me up, or {0} places it."
        ),
        ("star.placed", TextStar, "Placed", "I'll come and get you!"),
        ("star.back", TextStar, "Picked up again", "Back with you!"),
        ("star.none", TextStar, "None available", "I don't have a respawn buddy."),
        ("star.where", TextStar, "Bad place", "I can't place it here."),
        ("star.help", TextStar, "Helps on the spot", "Hold on, I've got you!"),
        ("star.breathe", TextStar, "Breathing CO₂", "Breathe in. Fresh CO₂!"),
        ("star.bye", TextStar, "Farewell", "Take care of yourself!"),
        // Speicherterminal am Wrack
        ("terminal.last", TextTerminal, "Display: last save", "LAST SAVE"),
        ("terminal.saved", TextTerminal, "Display: just saved", "SESSION SAVED"),
        ("terminal.never", TextTerminal, "Display: nothing saved", "NO SAVE YET"),
        ("terminal.unknown", TextTerminal, "Display: save without a time", "TIME UNKNOWN"),
        ("terminal.hint", TextTerminal, "Display: hint", "JUMP ON THE BUTTON TO SAVE"),
        ("terminal.done", TextTerminal, "Player after saving", "Saved. I can carry on from here."),
        // Anzeigen im Spiel
        ("intro.title", TextHud, "Intro screen", "Made with fantasy by FT <3"),
        (
            "intro.notice",
            TextHud,
            "Message after the intro",
            "Your journey won't save automatically. Why would it? It's your journey."
        ),
        ("level.title", TextHud, "Level up: title", "LEVEL UP"),
        ("level.sprint", TextHud, "Level up: sprint", "Sprint {0}"),
        ("level.health", TextHud, "Level up: health", "Health {0}   +{1:0} HP"),
        ("level.boost", TextHud, "Level up: boost jump", "Boost jump {0}   {1:0.0} m"),
        ("compass.n", TextHud, "Compass: north", "N"),
        ("compass.e", TextHud, "Compass: east", "E"),
        ("compass.s", TextHud, "Compass: south", "S"),
        ("compass.w", TextHud, "Compass: west", "W"),
        ("prompt.key", TextHud, "Use prompt: keyboard", "E"),
        ("prompt.pad", TextHud, "Use prompt: controller", "X"),
        ("prompt.sit", TextHud, "Use prompt: chair", "Sit down"),
        ("bike.helpPad", TextHud, "Motorbike: controls (controller)", "RT throttle · LT brake · left stick leans · hold a turn to drift"),
        ("bike.helpKeys", TextHud, "Motorbike: controls (keyboard)", "W throttle · S brake · A and D lean · hold a turn to drift"),
        ("bike.washedPad", TextHud, "Motorbike: controls once it can jump (controller)", "RT throttle · LT brake · A jump · hold a turn to drift"),
        ("bike.washedKeys", TextHud, "Motorbike: controls once it can jump (keyboard)", "W throttle · S brake · Space jump · hold a turn to drift"),
        ("show.start0", TextHud, "Arena host: race start", "And they are off! Tonight the boulevard belongs to speed!"),
        ("show.start1", TextHud, "Arena host: race start", "Lights out, engines roaring. What a start!"),
        ("show.pass0", TextHud, "Arena host: overtake", "Beautifully done! Right around the outside!"),
        ("show.pass1", TextHud, "Arena host: overtake", "What a move! He did not even signal!"),
        ("show.lead0", TextHud, "Arena host: new leader", "We have a new leader!"),
        ("show.lead1", TextHud, "Arena host: new leader", "The lead changes hands! Hold on to your hubcaps!"),
        ("show.up0", TextHud, "Arena host: motorbike overtakes", "The scrapyard bike flies past! Who let that one in?"),
        ("show.up1", TextHud, "Arena host: motorbike overtakes", "Unbelievable! Two wheels beat four!"),
        ("show.down0", TextHud, "Arena host: motorbike is overtaken", "Order is restored. The bike drops back."),
        ("show.down1", TextHud, "Arena host: motorbike is overtaken", "Chrome passes rust. As it should be."),
        ("show.jump0", TextHud, "Arena host: jump", "Airborne! Look at that hang time!"),
        ("show.jump1", TextHud, "Arena host: jump", "Did you see that? No wings, no shame!"),
        ("show.spin0", TextHud, "Arena host: spin", "He is facing the wrong way! Still looks expensive."),
        ("show.spin1", TextHud, "Arena host: spin", "A pirouette! The judges say nine point five."),
        ("show.lap0", TextHud, "Arena host: new lap", "Another lap gone. The snacks are still warm."),
        ("show.lap1", TextHud, "Arena host: new lap", "Across the line they go, nose to tail!"),
        ("show.last0", TextHud, "Arena host: last lap", "This is it! The final lap!"),
        ("show.last1", TextHud, "Arena host: last lap", "One lap to go! Everybody up on their springs!"),
        ("show.home0", TextHud, "Arena host: rival finishes", "Home safe, without a single scratch."),
        ("show.home1", TextHud, "Arena host: rival finishes", "Another one across the line! Splendid!"),
        ("show.win0", TextHud, "Arena host: victory", "I do not believe it! The bike wins! The bike wins!"),
        ("show.win1", TextHud, "Arena host: victory", "Ladies and limousines, your new champion!"),
        ("show.lost0", TextHud, "Arena host: defeat", "The favourite takes it. Champagne for the paintwork!"),
        ("show.lost1", TextHud, "Arena host: defeat", "Victory for the city! Better luck next time, little bike."),
        ("show.idle0", TextHud, "Arena host: filler", "What an evening! Every seat is taken."),
        ("show.idle1", TextHud, "Arena host: filler", "Popcorn is coming through the rows right now."),
        ("show.idle2", TextHud, "Arena host: filler", "Wave to the drones, darlings. You are on the big screen."),
        ("show.idle3", TextHud, "Arena host: filler", "Please remember: horns only when you feel like it."),
        ("race.jump", TextHud, "race.jump", "Jump in front of the guard to enter."),
            ("race.grid", TextHud, "race.grid", "Drive straight into the mint box. Race clockwise at the lights."),
            ("race.go", TextHud, "race.go", "GO!"),
            ("race.lap", TextHud, "race.lap", "LAP {0} / {1}    >    Keep right"),
            ("race.win", TextHud, "race.win", "First place!"),
            ("kid.hero", TextHud, "Children meet the champion", "Spike! Our racing hero!"),
            ("race.retry", TextHud, "race.retry", "Back to the grid. Get ready!"),
            ("vip.winner", TextHud, "vip.winner", "The new champion!"),
            ("vip.wash", TextHud, "vip.wash", "Gold treatment. Nothing but the best."),
            ("vip.palace", TextHud, "vip.palace", "The President awaits. Head straight north from the hub."),
            ("vip.deny", TextHud, "vip.deny", "Champions only. Win the race first."),
            ("vip.alone", TextHud, "vip.alone", "The champion may enter. Leave the scrap outside."),
            ("vip.left", TextHud, "vip.left", "He never even looked back."),
            ("bike.thanks1", TextHud, "Motorbike sees itself clean", "Is that... me? So clean..."),
        ("bike.thanks2", TextHud, "Motorbike is happy", "I have not shone like this in years!"),
        ("bike.thanks3", TextHud, "Motorbike thanks", "Thank you. Thank you, forever! Nearly spotless."),
        ("party.prompt", TextHud, "Party: meet the rich girl, {0} = button", "{0} · Say hello"),
        ("party.skip", TextHud, "Party: skip the scene, {0} = button", "{0} · Skip"),
        ("bike.jumpPad", TextHud, "Motorbike can jump (controller), {0} = button", "New: {0} jump · hold a turn to drift"),
        ("bike.jumpKeys", TextHud, "Motorbike can jump (keyboard)", "New: Space jump · hold a turn to drift"),
        ("police.1", TextHud, "Police are puzzled 1", "Who did this? Did anyone see a suspect?"),
        ("police.2", TextHud, "Police are puzzled 2", "No tyre marks we recognise..."),
        ("police.3", TextHud, "Police are puzzled 3", "Case unsolved. Nobody gets through anyway."),
        ("police.tow", TextHud, "Police recovery", "Spare me the excuses. Lift it. Now."),
        ("police.gone", TextHud, "Police departure", "Back to the yard. Keep our boulevard spotless."),
        ("police.pool", TextHud, "Police at the fountain", "It's a private fountain. Take your empty tank elsewhere."),
        ("bouncer.no", TextHud, "Bouncer refuses", "Clean vehicles only, darling."),
        ("bouncer.look", TextHud, "Bouncer inspects", "Hm... shiny. But that scratch..."),
        ("bouncer.ok", TextHud, "Bouncer lets through", "Character. I like it. Go on up."),
        ("sign.arena", TextHud, "City sign: arena", "ARENA"),
        ("sign.airport", TextHud, "City sign: airport", "AIRPORT"),
        ("sign.palace", TextHud, "City sign: president", "PALACE"),
        ("sign.lift", TextHud, "City sign: elevator", "LIFT"),
        ("sign.hub", TextHud, "City sign: back to the hub", "HUB"),
        ("sign.fuel", TextHud, "Sign at the petrol station", "PREMIUM FUEL"),
        ("sign.coffee", TextHud, "Sign at the espresso bar", "ESPRESSO"),
        ("sign.hats", TextHud, "Sign at the hat boutique", "HAUTE HATS"),
        ("sign.photo", TextHud, "Sign at the photo stand", "SMILE"),
        ("sign.clean", TextHud, "Sign at the elevator", "CLEAN CARS ONLY"),
        ("prompt.next", TextHud, "Use prompt: next line", "Next"),
        ("prompt.follow", TextHud, "Use prompt: gorilla", "Follow me"),
        ("prompt.stay", TextHud, "Use prompt: gorilla follows", "Go home"),
        ("time.day", TextHud, "Clock: day", "day"),
        ("time.dusk", TextHud, "Clock: dusk", "dusk"),
        ("time.night", TextHud, "Clock: night", "night"),
        ("time.dawn", TextHud, "Clock: dawn", "dawn"),
        ("time.fixedDay", TextHud, "Clock: always day", "DAY"),
        ("time.fixedNight", TextHud, "Clock: always night", "NIGHT"),
        ("time.fixed", TextHud, "Clock: stopped", "fixed"),
        // Hologramm
        ("stats.title", TextStats, "Title", "V-tistics"),
        ("stats.version", TextStats, "Subtitle", "BaunzTrack1.0"),
        ("stats.speed", TextStats, "Speed", "{0:0.0} m/s"),
        ("stats.boost", TextStats, "Speed bonus", "×{0:0.00}"),
        ("stats.level", TextStats, "Level", "LV {0}/{1}"),
        ("stats.air", TextStats, "Health symbol", "CO₂"),
        ("stats.life", TextStats, "Health", "{0:0}/{1:0} HP"),
        ("stats.nextSprint", TextStats, "Next sprint level", "Next: sprint {0:0} s"),
        ("stats.maxSprint", TextStats, "Highest sprint level", "Sprint at highest level"),
        ("stats.nextHealth", TextStats, "Next health level", "Next: heal {0:0} HP"),
        ("stats.maxHealth", TextStats, "Highest health level", "Health at highest level"),
        ("stats.jump", TextStats, "Boost jump", "Boost {0:0.0} m"),
        ("stats.nextBoost", TextStats, "Next boost jump level", "Next: {0:0} boost jumps"),
        ("stats.maxBoost", TextStats, "Highest boost jump level", "Boost jump at highest level"),
        // Pausemenü und Anzeigen-Editor
        ("menu.paused", TextMenus, "Title", "PAUSED"),
        ("menu.audio", TextMenus, "Page audio", "Audio"),
        ("menu.display", TextMenus, "Page display", "Display"),
        ("menu.hud", TextMenus, "Page HUD", "HUD"),
        ("menu.controls", TextMenus, "Page controls", "Controls"),
        ("menu.graphics", TextMenus, "Page graphics", "Graphics"),
        ("menu.resume", TextMenus, "Resume", "Resume"),
        ("menu.restart", TextMenus, "Restart", "Restart game"),
        ("menu.quit", TextMenus, "Quit", "Quit game"),
        ("quit.title", TextMenus, "Quit warning: title", "WARNING"),
        ("quit.last", TextMenus, "Quit warning: line above the time", "Last saved at"),
        ("quit.never", TextMenus, "Quit warning: nothing saved", "Nothing saved yet"),
        ("quit.unknown", TextMenus, "Quit warning: time unknown", "Unknown (saved with an older version)"),
        ("quit.good", TextMenus, "Quit warning: quit", "I'm good"),
        ("quit.back", TextMenus, "Quit warning: go back", "Oh sh#@"),
        ("menu.on", TextMenus, "Switch on", "On"),
        ("menu.off", TextMenus, "Switch off", "Off"),
        ("menu.pressKey", TextMenus, "Waiting for a key", "Press a key…"),
        ("hud.compass", TextMenus, "Element: compass", "Compass"),
        ("hud.daytime", TextMenus, "Element: time", "Time of day"),
        ("hud.level", TextMenus, "Element: level", "Level up"),
        ("hud.stats", TextMenus, "Element: hologram", "V-tistics"),
        ("hud.speech", TextMenus, "Element: speech", "Speech bubbles"),
        ("hud.feedback", TextMenus, "Element: hints", "Hints"),
        ("hud.prompt", TextMenus, "Element: prompt", "Button prompt"),
        ("hud.touch", TextMenus, "Element: touch", "Touch controls"),
        ("hud.hidden", TextMenus, "Hidden element, {0} = name", "{0}  (off)"),
        ("hud.example", TextMenus, "Example hint", "This is a hint."),
        ("hud.size", TextMenus, "HUD: size", "Size"),
        ("hud.opacity", TextMenus, "HUD: opacity", "Opacity"),
        ("hud.visible", TextMenus, "HUD: visible", "Visible"),
        ("hud.x", TextMenus, "HUD: left / right", "Left / right"),
        ("hud.y", TextMenus, "HUD: up / down", "Up / down"),
        (
            "hud.note",
            TextMenus,
            "HUD: note",
            "Position is relative to the normal place. Speech bubbles, hints, prompts and V-tistics still follow the character or object they belong to."
        ),
        ("hud.resetOne", TextMenus, "HUD: reset one", "Reset this element"),
        ("hud.resetAll", TextMenus, "HUD: reset all", "Reset all elements"),
        ("hud.arrange", TextMenus, "HUD: arrange", "Arrange on screen"),
        ("hudEditor.resetOne", TextMenus, "Arrange: reset one", "Reset this"),
        ("hudEditor.resetAll", TextMenus, "Arrange: reset all", "Reset all"),
        ("hudEditor.done", TextMenus, "Arrange: done", "Done"),
        // Einstellungen
        ("options.master", TextOptions, "Overall volume", "Master"),
        ("options.music", TextOptions, "Music", "Music"),
        ("options.effects", TextOptions, "Effects", "Effects"),
        ("options.nature", TextOptions, "Ambience", "Ambience"),
        ("options.body", TextOptions, "Character sounds", "Character"),
        ("options.textSize", TextOptions, "Text size", "Text size"),
        ("options.screenEffects", TextOptions, "Screen effects", "Screen effects"),
        ("options.flashes", TextOptions, "Flashes", "Lightning and flashes"),
        ("options.mild", TextOptions, "Camera motion", "Reduce camera motion"),
        ("options.menuSize", TextOptions, "Menu size", "Size of this menu"),
        ("options.characterSize", TextOptions, "Character size", "Size of character setup"),
        ("options.resultSize", TextOptions, "End screen size", "Size of end screens"),
        ("options.debugSize", TextOptions, "Debug menu size", "Size of debug menu"),
        ("options.resetDisplay", TextOptions, "Reset display", "Reset display"),
        ("options.mouse", TextOptions, "Mouse sensitivity", "Mouse sensitivity"),
        ("options.pad", TextOptions, "Controller sensitivity", "Controller sensitivity"),
        ("options.invert", TextOptions, "Invert look", "Invert vertical look"),
        ("options.invertDrive", TextOptions, "Invert drive camera", "Invert Drive Camera"),
        ("options.statsKey", TextOptions, "Hologram key", "V-tistics key"),
        ("options.respawnKey", TextOptions, "Respawn item key", "Respawn item key"),
        ("options.fistKey", TextOptions, "Fists key", "Fists key"),
        ("options.gloveKey", TextOptions, "Snowball glove key", "Snow glove key"),
        ("options.rodKey", TextOptions, "Fishing rod key", "Rod key"),
        ("options.wheelSwap", TextOptions, "Mouse wheel switches", "Wheel switches"),
        ("options.sprintToggle", TextOptions, "Sprint toggle", "Sprint Toggle"),
        ("options.crouchToggle", TextOptions, "Crouch toggle", "Crouch Toggle"),
        ("options.resolution", TextOptions, "Resolution", "Resolution"),
        ("options.native", TextOptions, "Resolution of the screen", "Screen default"),
        ("options.apply", TextOptions, "Apply resolution", "Apply"),
        ("options.fullscreen", TextOptions, "Fullscreen", "Fullscreen"),
        ("options.limit", TextOptions, "Frame rate limit", "FPS limit"),
        ("options.fps", TextOptions, "Frame rate", "{0} FPS"),
        ("options.unlimited", TextOptions, "No frame rate limit", "Unlimited"),
        ("options.monitor", TextOptions, "Monitor", "Monitor"),
        ("options.monitorName", TextOptions, "Monitor without a name", "Display {0}"),
        ("fx.advanced", TextOptions, "Advanced graphics", "Advanced graphics"),
        ("fx.reflectNormal", TextOptions, "Normal reflections", "Reflection Toggle: Normal"),
        ("fx.reflectPlanar", TextOptions, "Planar reflections", "Reflection Toggle: Planar"),
        ("fx.reflectNormalHint", TextOptions, "Normal reflection hint", "Surface highlights"),
        ("fx.reflectPlanarHint", TextOptions, "Planar reflection hint", "Live mirrors and water"),
        ("fx.graphicsBack", TextOptions, "Back to graphics", "Back to graphics"),
        ("fx.blurMild", TextOptions, "Off with reduced motion", "Off with reduced motion"),
        ("fx.gradeOff", TextOptions, "Screen effects set to zero", "Screen effects set to zero"),
        ("fx.Noise", TextOptions, "Procedural noise", "Procedural noise"),
        ("fx.NoiseHint", TextOptions, "Fine surface detail", "Fine surface detail"),
        ("fx.AO", TextOptions, "Ambient occlusion", "Ambient occlusion"),
        ("fx.AOHint", TextOptions, "Shading in tight corners", "Shading in tight corners"),
        ("fx.Soft", TextOptions, "Soft shadows", "Soft shadows"),
        ("fx.SoftHint", TextOptions, "Filtered shadow edges", "Filtered shadow edges"),
        ("fx.Scatter", TextOptions, "Subsurface scattering", "Subsurface scattering"),
        ("fx.ScatterHint", TextOptions, "Backlit skin and leaves", "Backlit skin and leaves"),
        ("fx.Volume", TextOptions, "Volumetric light", "Volumetric light"),
        ("fx.VolumeHint", TextOptions, "Sunlight through mist", "Sunlight through mist"),
        ("fx.Blur", TextOptions, "Motion blur", "Motion blur"),
        ("fx.BlurHint", TextOptions, "Camera turns", "Camera turns"),
        ("fx.Grade", TextOptions, "Color grading", "Color grading"),
        ("fx.GradeHint", TextOptions, "Biome color tones", "Biome color tones"),
        ("options.lite", TextOptions, "Simple graphics", "Simple graphics"),
        (
            "options.liteNote",
            TextOptions,
            "Note: simple graphics",
            "Simple graphics and a lower resolution run faster and keep the device cooler."
        ),
        ("options.sync", TextOptions, "Vertical sync", "Vertical sync"),
        (
            "options.syncOn",
            TextOptions,
            "Note: sync on",
            "Vertical sync follows the screen ({0} Hz), without tearing. A lower FPS limit still applies."
        ),
        (
            "options.syncYields",
            TextOptions,
            "Note: limit replaces sync",
            "This FPS limit does not fit a {0} Hz screen, so vertical sync pauses and the limit applies."
        ),
        (
            "options.syncOff",
            TextOptions,
            "Note: sync off",
            "Vertical sync is off. Only the FPS limit applies, the picture may tear. Screen: {0} Hz."
        ),
        ("options.resetGraphics", TextOptions, "Reset graphics", "Reset graphics"),
        // Zahleneingabe
        ("number.range", TextMenus, "Number entry: limits, {0} and {1}", "Allowed: {0} to {1}"),
        ("number.unlimited", TextMenus, "Number entry: frame limit", "(0 = unlimited)"),
        ("number.sign", TextMenus, "Number entry: sign", "+ / -"),
        ("number.delete", TextMenus, "Number entry: delete", "Del"),
        ("number.cancel", TextMenus, "Number entry: cancel", "Cancel"),
        ("number.ok", TextMenus, "Number entry: confirm", "OK"),
        (
            "number.hint.pad",
            TextHints,
            "Number entry: controller",
            "A  press    X  delete    Y  OK    B  cancel"
        ),
        (
            "number.hint.keys",
            TextHints,
            "Number entry: keyboard",
            "Type digits    Enter  OK    Esc  cancel"
        ),
        // Tastenübersicht: Aktion, Tastatur, Controller
        ("controls.move", TextControls, "Move", "Move"),
        ("controls.move.keys", TextControls, "Move: keyboard", "W A S D"),
        ("controls.move.pad", TextControls, "Move: controller", "Left stick"),
        ("controls.look", TextControls, "Look", "Look"),
        ("controls.look.keys", TextControls, "Look: keyboard", "Mouse"),
        ("controls.look.pad", TextControls, "Look: controller", "Right stick"),
        ("controls.jump", TextControls, "Jump", "Jump"),
        ("controls.jump.keys", TextControls, "Jump: keyboard", "Space"),
        ("controls.jump.pad", TextControls, "Jump: controller", "A"),
        ("controls.use", TextControls, "Use", "Use"),
        ("controls.use.keys", TextControls, "Use: keyboard", "E"),
        ("controls.use.pad", TextControls, "Use: controller", "X"),
        ("controls.attack", TextControls, "Attack", "Attack / aim"),
        ("controls.attack.keys", TextControls, "Attack: keyboard", "Left / right click"),
        ("controls.attack.pad", TextControls, "Attack: controller", "RT / LT"),
        ("controls.sprint", TextControls, "Sprint", "Sprint / sneak"),
        ("controls.sprint.keys", TextControls, "Sprint: keyboard", "Shift / C"),
        ("controls.sprint.pad", TextControls, "Sprint: controller", "LB / B"),
        ("controls.stats", TextControls, "Hologram", "V-tistics"),
        ("controls.stats.pad", TextControls, "Hologram: controller", "Y"),
        ("controls.respawn", TextControls, "Respawn item", "Place respawn item"),
        ("controls.weapon", TextControls, "Fists or glove", "Fists / snow glove"),
        ("controls.weapon.wheel", TextControls, "Fists or glove: mouse", "Mouse wheel"),
        ("controls.weapon.pad", TextControls, "Fists or glove: controller", "D-pad left / right"),
        ("controls.respawn.pad", TextControls, "Respawn item: controller", "R3"),
        // Figureneditor
        ("look.title", TextLook, "Title", "Where Is Home"),
        ("look.model", TextLook, "Model", ""),
        ("look.skin", TextLook, "Skin tone", ""),
        ("look.hair", TextLook, "Hair style", ""),
        ("look.pack", TextLook, "Backpack color", ""),
        ("look.start", TextLook, "Label under the start lever", ""),
        ("look.shoes", TextLook, "Shoe color", ""),
        ("look.beard", TextLook, "Beard type", ""),
        ("look.terminal", TextLook, "Robot screen", ""),
        ("launch.skip", TextLook, "Skip the launch", "Press any button to skip"),
        // Bedienhinweise am unteren Rand der Fenster
        (
            "hint.pause.pad",
            TextHints,
            "Pause: controller",
            "LB / RB  page    D-pad  select / change    A  confirm    X  reset    Y  type number    B  back"
        ),
        ("hint.pause.keys", TextHints, "Pause: keyboard", "Esc  back to the game"),
        ("hint.result.pad", TextHints, "End: controller", "D-pad  select      A  confirm"),
        (
            "hint.look.pad",
            TextHints,
            "Character: controller",
            "A  confirm    X  random    Right stick  rotate"
        ),
        (
            "hint.look.keys",
            TextHints,
            "Character: mouse",
            "Drag or arrow keys  rotate    R  random look"
        ),
        (
            "hint.hud.pad",
            TextHints,
            "Arrange: controller",
            "LB / RB  element    D-pad  select and change    X  reset value    Y  type number    B  back"
        ),
        (
            "hint.hud.keys",
            TextHints,
            "Arrange: mouse",
            "Drag an element to move it      Mouse wheel changes its size      Esc  back"
        ),
        // Tasten der Touch-Steuerung
        ("touch.snow", TextTouch, "Throw", "SNOW"),
        ("touch.jump", TextTouch, "Jump", "JUMP"),
        ("touch.aim", TextTouch, "Aim", "AIM"),
        ("touch.use", TextTouch, "Use", "USE"),
        ("touch.sneak", TextTouch, "Sneak", "SNEAK"),
        ("touch.run", TextTouch, "Run", "RUN"),
        ("touch.weapon", TextTouch, "Fists or glove", "SWAP"),
        ("touch.star", TextTouch, "Respawn item", "R"),
        ("touch.stats", TextTouch, "Hologram", "STATS"),
        ("touch.pause", TextTouch, "Pause", "PAUSE"),
        ("touch.resume", TextTouch, "Resume", "RESUME"),
        ("touch.debug", TextTouch, "Debug menu", "DEBUG"),
    };

    TextEntry[] texts; // alle Texte in der Reihenfolge von textTable
    Dictionary<string, TextEntry> textByKey;

    /// <summary>Alle Texte. Beim ersten Zugriff werden die eigenen Fassungen geladen.</summary>
    TextEntry[] Texts()
    {
        if (texts != null)
            return texts;
        textByKey = new Dictionary<string, TextEntry>(textTable.Length);
        texts = new TextEntry[textTable.Length];
        for (int i = 0; i < texts.Length; i++)
        {
            var (key, group, label, text) = textTable[i];
            texts[i] = new TextEntry(key, group, label, text);
            textByKey.Add(key, texts[i]);
        }
        return texts;
    }

    /// <summary>Aktueller Text zu einem Schlüssel.</summary>
    string Txt(string key)
    {
        Texts();
        return textByKey.TryGetValue(key, out TextEntry entry) ? entry.Text : key;
    }

    /// <summary>Aktueller Text mit eingesetzten Werten für {0} und {1}.</summary>
    string Txt(string key, params object[] values)
    {
        Texts();
        return textByKey.TryGetValue(key, out TextEntry entry) ? entry.Fill(values) : key;
    }

    int ChangedTexts()
    {
        int count = 0;
        foreach (TextEntry entry in Texts())
            if (entry.Changed)
                count++;
        return count;
    }

    /// <summary>Speichert alle geänderten Texte. Eine Vorgabe braucht keinen Eintrag.</summary>
    void KeepTexts()
    {
        foreach (TextEntry entry in Texts())
        {
            if (!entry.Changed)
                continue;
            if (entry.Own)
                PlayerPrefs.SetString(entry.PrefKey, entry.Text);
            else
                PlayerPrefs.DeleteKey(entry.PrefKey);
            entry.saved = entry.Text;
        }
        PlayerPrefs.Save();
    }

    /// <summary>Nimmt alle nicht gespeicherten Änderungen zurück.</summary>
    void DiscardTexts()
    {
        foreach (TextEntry entry in Texts())
            if (entry.Changed)
                entry.Text = entry.saved;
    }

    /// <summary>Setzt eine Gruppe von Texten auf die Vorgabe.</summary>
    void ResetTexts(string group)
    {
        foreach (TextEntry entry in Texts())
            if (entry.group == group && entry.Own)
                entry.Text = entry.standard;
    }
}
