using System;
using System.Collections.Generic;
using UnityEngine;
using static StoryMaker.Make;

namespace StoryMaker
{
    public static partial class StoryFactory
    {
        /// <summary>A short horror story in the haunted house, with someone who hunts the player and four endings. Made to be taken apart and rebuilt.</summary>
        public static Story Horror()
        {
            var s = new Story { title = "Do Not Wake Her", author = "Story Maker", description = "Your car dies outside a house where someone is asleep. A short horror story with four endings - open it in the editor to see how it scares you." };
            var robin = CharacterCatalog.BaseMale("Robin");
            robin.styles["top"] = "Jacket"; robin.styles["hair"] = "Short"; robin.styles["shoes"] = "Boots"; robin.colors["top"] = Hex.Parse("#3E4A56"); robin.colors["bottom"] = Hex.Parse("#2B2E36");
            s.characters.Add(robin);
            var p = s.player; p.design = robin.id; p.firstPerson = p.flashlight = true; p.canJump = p.canPunch = false; p.walkSpeed = 2.4f; p.runSpeed = 4.9f; p.healthBar = "Never";
            var inside = new VariableDef { name = "Inside the house", type = VarType.YesNo, value = "no" }; var awake = new VariableDef { name = "She is awake", type = VarType.YesNo, value = "no" }; s.variables.Add(inside); s.variables.Add(awake);
            var key = new ItemDef { name = "Front door key", description = "Cold, and heavier than it looks.", color = Hex.Parse("#C9963A") }; var doll = new ItemDef { name = "Porcelain doll", description = "Somebody has kissed the paint off her forehead.", color = Hex.Parse("#EFE6DA") }; s.items.Add(key); s.items.Add(doll);
            var sc = NewScene("The house", "Haunted house"); s.scenes.Add(sc); s.startScene = sc.id; var o = sc.objects;

            // ---- What is already in the house ----
            SceneObject Find(string name) => o.Find(x => x.name == name);
            SceneObject Under(SceneObject top, Predicate<SceneObject> which) { foreach (var x in o) if (x.parent == top.id) { if (which(x)) return x; var deeper = Under(x, which); if (deeper != null) return deeper; } return null; }
            string Lamp(SceneObject x) => Under(x, y => y.light != null).id;
            SceneObject frontDoor = Find("Front door"), phone = Find("Telephone"), rocker = Find("Rocking chair"), gramophone = Find("Gramophone"), chair = Find("Kitchen chair"), horse = Find("Rocking horse"), dollInBath = Find("Porcelain doll"), crib = Find("Crib"), wardrobe = Find("Wardrobe");
            string hallLamp = Lamp(Find("Chandelier")), bulb = Lamp(Find("Bare bulb")), safeDoor = Under(Find("Safe"), x => x.name == "Safe door").id;
            var lamps = o.FindAll(x => x.name == "Wall lamp"); lamps.Sort((a, b) => a.pos.x.CompareTo(b.pos.x)); string westLamp = Lamp(lamps[0]), eastLamp = Lamp(lamps[2]);

            // ---- Her ----
            SceneObject Place(string name, float x, float z, float yaw = 0, float y = 0.1f) { var m = Marker(name, V(x, y, z), yaw); o.Add(m); return m; }
            var figure = ReadyPeople.Make("Pale woman", V(-7.6f, 0.1f, 0), 90); figure.name = "Shape in the dark"; figure.Hidden(); figure.actor.fight = "Ignore it"; figure.actor.safe = true;
            var she = ReadyPeople.Make("Pale woman", V(2, 0.1f, -4.5f), 200); she.name = "The pale woman"; she.Hidden(); she.actor.behaviour = "Patrol"; she.actor.fight = "Attack on sight"; she.actor.safe = true; she.actor.sight = 9; she.actor.skill = 0.7f; she.actor.expression = "Angry";
            o.Add(figure); o.Add(she); o.Add(Light(V(0, 1.9f, 0.8f), "#A9C2CC", 0.8f, 2.6f, she.id)); o[o.Count - 1].name = "Pale glow";
            // First to the hall and past the study, then round every other room.
            foreach (var (name, x, z) in new[] { ("Her way 1", 2.3f, 0f), ("Her way 2", 0f, 3f), ("Her way 3", -4.2f, 4.2f), ("Her way 4", -7.3f, 0f), ("Her way 5", -5.6f, -2.8f), ("Her way 6", -1.6f, 0f), ("Her way 7", -1.6f, -2.4f), ("Her way 8", 7.3f, 0f), ("Her way 9", 7.2f, 2.2f), ("Her way 10", 6.7f, -2.4f), ("Her way 11", 2.4f, -3.6f) }) she.actor.patrol.Add(Place(name, x, z).id);
            var herFace = Cam("Her face", V(0.05f, 1.72f, 0.72f), V(2, 180, 5), 52); herFace.parent = she.id; o.Add(herFace);

            var byCrib = Place("By the crib", 2, -4.6f, 218); var inCrib = Place("In the crib", 1.1f, -5.35f, 180, 0.58f); var atSink = Place("At the bathroom sink", -1.05f, -3.3f, 90); var behind = Place("Behind you", -2.15f, -3.1f, 95); var inWall = Place("Inside the wall", -4.4f, 0.9f, 0, 1.4f); var attic = Place("There is no upstairs", 0, 0, 0, 3.6f);
            var nurseryShot = Cam("Nursery shot", V(4.1f, 1.9f, -1.5f), V(9, 212, 0), 48); var cribShot = Cam("Crib shot", V(0.4f, 1.5f, -6.05f), V(8, 46, 0), 66); var mirrorShot = Cam("Mirror shot", V(-0.24f, 1.66f, -3.3f), V(2, 270, 0), 58); o.Add(nurseryShot); o.Add(cribShot); o.Add(mirrorShot);

            // ---- Short names for the steps used most ----
            StoryAction Sound(string sound, SceneObject at = null, float volume = 0.9f, float pitch = 1) => Do("sound", "sound", sound, "volume", Num(volume), "pitch", Num(pitch), "at", at == null ? "" : at.id);
            StoryAction Wait(float seconds) => Do("wait", "seconds", Num(seconds));
            StoryAction Lit(string light, float brightness, float seconds = 0.05f) => Do("light", "light", light, "intensity", Num(brightness), "color", "#FFB76B", "seconds", Num(seconds));
            StoryAction Text(string text, float seconds = 4) => Do("subtitle", "text", text, "seconds", Num(seconds));
            StoryAction Turn(SceneObject trigger, bool on) => Do("switch", "trigger", trigger.id, "state", on ? "On" : "Off");
            StoryAction[] Steps(params StoryAction[] steps) => steps;
            Condition Yes(VariableDef v, bool yes = true) => Is(v.id, yes ? "yes" : "no");
            SceneObject When(string name, TriggerWhen when, Vector3 at, Vector3 size, params StoryAction[] steps) { var t = Trigger(name, when, at, size, steps); o.Add(t); return t; }
            SceneObject Use(string name, string prompt, bool once, Vector3 at, Vector3 size, params StoryAction[] steps) { var t = When(name, TriggerWhen.Interact, at, size, steps); t.trigger.prompt = prompt; t.trigger.once = once; return t; }
            SceneObject Clock(string name, float every, params StoryAction[] steps) { var t = When(name, TriggerWhen.Timer, V(3, 1.5f, 9), Vector3.one, steps); t.trigger.timer = every; t.trigger.once = t.trigger.enabled = false; return t; }
            void Only(SceneObject t, params Condition[] conditions) => t.trigger.conditions.AddRange(conditions);

            // ---- Things that repeat until they are switched off ----
            var ringing = Clock("The phone rings", 3.2f, Sound("Phone ring", phone));
            var noises = Clock("House noises", 21);
            var any = Do("random"); noises.trigger.actions.Add(any);
            any.choices.Add(Choice("Footsteps above", Sound("Footstep", attic, 1, 0.6f), Wait(0.7f), Sound("Footstep", attic, 1, 0.55f), Wait(0.7f), Sound("Footstep", attic, 1, 0.6f)));
            any.choices.Add(Choice("A knock", Sound("Knock", crib, 0.9f, 0.6f)));
            any.choices.Add(Choice("The lights dip", Lit(hallLamp, 0.4f), Lit(westLamp, 0.2f), Lit(eastLamp, 0.2f), Wait(0.9f), Lit(hallLamp, 2.5f), Lit(westLamp, 2.5f), Lit(eastLamp, 2.5f)));
            any.choices.Add(Choice("A door", Sound("Door open", wardrobe, 0.8f, 0.6f)));
            var heart = Clock("Her heartbeat", 1.5f, Sound("Heartbeat", she, 1, 0.9f));

            // ---- Outside ----
            When("Opening", TriggerWhen.SceneStarts, V(-3, 1, 21.6f), Vector3.one,
                Do("title", "title", "Do Not Wake Her", "sub", "A horror story", "seconds", "3"), Text("The engine is dead. So is your phone. There is a light on upstairs.", 5), Do("objective", "text", "Get out of the storm"), Wait(5.5f), Text("F switches your flashlight on and off.", 5));
            var car = Use("The car", "Sit in the car", false, V(3.6f, 1, 23.6f), V(5.4f, 2.4f, 3.6f), Say(ActionCatalog.Narrator, "You could lock the doors and wait for the morning.",
                Choice("Wait here", Sound("Door close"), Do("fade", "to", "Black", "seconds", "2.5"), Sound("Knock", null, 1, 0.8f), Wait(1.5f), Do("end", "name", "Morning", "text", "Something knocked on the window all night. You didn't look.\n\nIn the daylight there is no house. Only a gate, and a path that stops.", "mood", "Secret")),
                Choice("Go to the house")));
            Only(car, Yes(inside, false));

            // ---- The hall ----
            When("The door shuts", TriggerWhen.PlayerEnters, V(0, 1.1f, 4.3f), V(3.8f, 2.2f, 1.3f),
                Do("set", "var", inside.id, "value", "yes"), Do("rotate", "what", frontDoor.id, "by", "0 -92 0", "seconds", "0.18"), Sound("Door close", frontDoor, 1, 0.7f), Do("shake", "strength", "0.7", "seconds", "0.4"), Lit(hallLamp, 0), Do("lightning"), Wait(1.4f), Lit(hallLamp, 2.5f, 0.6f),
                Do("objective_done", "text", "Get out of the storm"), Text("There is no handle on this side.", 3.5f), Do("objective", "text", "Find a way out"), Turn(noises, true), Wait(2), Turn(ringing, true));
            var tryDoor = Use("Try the front door", "Try the door", false, V(0, 1.1f, 5.7f), V(2, 2.2f, 1.5f), If(Has(key.id),
                Steps(Turn(heart, false), Sound("Door open", frontDoor), Do("rotate", "what", frontDoor.id, "by", "0 92 0", "seconds", "0.5"), Do("fade", "to", "Black", "seconds", "1.2"), Do("end", "name", "The Long Road", "text", "You run until there are street lamps. You tell nobody which house it was.\n\nSome nights your phone rings at ten to three. You let it ring.", "mood", "Neutral")),
                Steps(Sound("Thud", frontDoor), Text("Locked. It needs a key.", 3))));
            Only(tryDoor, Yes(inside));
            var answer = Use("Answer the phone", "Answer", true, V(1.3f, 1, 2.3f), V(1.5f, 2.2f, 1.7f),
                Turn(ringing, false), Sound("Click", phone), Say(ActionCatalog.Narrator, "Shh. She's asleep.\n\nThe key is in the safe in Papa's study. It opens at the time he stopped the clock.").With("name", "A small voice"),
                Say(ActionCatalog.Narrator, "If you take it she'll come and look. She looks everywhere.\n\nTurn your light off when she's close.").With("name", "A small voice"), Do("objective", "text", "Open the safe in the study"), Wait(0.6f), Text("The cord ends in the air behind the table. It isn't plugged in to anything.", 5));
            Only(answer, Yes(inside));
            Use("The clock", "Look at the clock", false, V(-1.35f, 1, 2.1f), V(1.4f, 2.2f, 1.5f), Text("It has stopped at ten to three.", 3.5f));

            // ---- Scares ----
            var shape = When("Something in the corridor", TriggerWhen.PlayerEnters, V(-2.9f, 1.1f, 0), V(1.2f, 2.2f, 1.7f),
                Lit(westLamp, 0), Wait(0.7f), Do("show", "what", figure.id, "style", "Instant"), Lit(westLamp, 5), Sound("Scare", figure, 0.9f), Wait(0.6f), Lit(westLamp, 0), Do("hide", "what", figure.id, "style", "Instant"), Wait(0.9f), Lit(westLamp, 2.5f, 0.4f));
            var needle = Use("Lift the needle", "Lift the needle", true, V(-5.1f, 1, 1.9f), V(1.6f, 2.2f, 1.5f), Sound("Click", gramophone), Do("motion", "what", rocker.id, "motion", "Stop"), Do("music", "music", "Mystery", "seconds", "0"), Wait(1.6f), Sound("Knock", inWall, 1, 0.8f), Wait(1.4f), Sound("Knock", inWall, 1, 0.7f), Text("Something is knocking. It is inside the wall.", 4));
            needle.trigger.enabled = false;
            var music = When("The music starts", TriggerWhen.PlayerEnters, V(-5.6f, 1.1f, 3.6f), V(5.4f, 2.2f, 4.6f),
                Sound("Click", gramophone), Do("music", "music", "Lullaby", "seconds", "0.2", "volume", "0.45"), Do("motion", "what", rocker.id, "motion", "Sway", "speed", "0.8"), Wait(1.5f), Text("Nobody is in the chair.", 3), Turn(needle, true));
            var kitchen = When("Someone at the table", TriggerWhen.PlayerEnters, V(5.4f, 1.1f, 3.4f), V(6, 2.2f, 4.6f),
                Wait(0.8f), Do("move", "what", chair.id, "by", "-0.9 0 0", "seconds", "0.35"), Sound("Thud", chair), Wait(1), Lit(bulb, 0), Sound("Glass break", chair, 0.8f), Wait(0.8f), Lit(bulb, 2.5f, 0.3f));
            var mirror = Use("The mirror", "Look in the mirror", true, V(-0.95f, 1, -3.3f), V(1.5f, 2.2f, 1.4f),
                Do("teleport", "who", ActionCatalog.Player, "to", atSink.id), Do("teleport", "who", figure.id, "to", behind.id),
                Cutscene(Do("camera", "camera", mirrorShot.id, "bars", "no"), Text("You look tired.", 1.8f), Wait(2.2f), Do("show", "what", figure.id, "style", "Instant"), Sound("Scare", null, 1), Do("shake", "strength", "1", "seconds", "0.4"), Wait(0.7f)).With("seconds", "0"),
                Do("hide", "what", figure.id, "style", "Instant"));
            var rocking = When("The rocking horse", TriggerWhen.PlayerEnters, V(2.4f, 1.1f, -3.4f), V(4, 2.2f, 4.4f), Do("motion", "what", horse.id, "motion", "Sway", "speed", "0.9"), Sound("Footstep", horse, 0.7f, 0.7f), Wait(5), Do("motion", "what", horse.id, "motion", "Stop"));
            foreach (var t in new[] { shape, music, kitchen, mirror, rocking }) Only(t, Yes(inside), Yes(awake, false));

            // ---- She wakes ----
            var wakes = When("She wakes", TriggerWhen.OnlyWhenCalled, V(2.3f, 1, -2), Vector3.one,
                Do("set", "var", awake.id, "value", "yes"), Turn(noises, false), Turn(ringing, false), Do("motion", "what", rocker.id, "motion", "Stop"), Do("music", "music", "Tense", "volume", "0.55", "seconds", "0.5"), Lit(hallLamp, 0), Lit(westLamp, 0), Lit(eastLamp, 0), Lit(bulb, 0), Sound("Whoosh", null, 0.8f, 0.6f), Wait(1),
                Cutscene(Do("show", "what", she.id, "style", "Instant"), Do("camera", "camera", nurseryShot.id), Sound("Heartbeat"), Wait(1.6f), Sound("Heartbeat"), Do("face", "who", she.id, "to", nurseryShot.id), Wait(1.4f), Do("lightning"), Sound("Scare", null, 0.8f), Wait(0.7f)).With("seconds", "0"),
                Turn(heart, true), Do("objective", "text", "Get to the front door"), Text("She is awake.", 3), Do("checkpoint"));
            var caught = When("She has you", TriggerWhen.Hurt, V(0, 1, 9), Vector3.one, Cutscene(Do("camera", "camera", herFace.id, "bars", "no"), Sound("Scare", null, 1), Do("shake", "strength", "2", "seconds", "0.9"), Wait(0.9f), Do("fade", "to", "Black", "seconds", "0.08")).With("skip", "no"), Do("defeat", "who", ActionCatalog.Player));
            Only(caught, Yes(awake));

            // ---- The study ----
            Use("The letter", "Read the letter", false, V(-6.2f, 1, -4.95f), V(1.9f, 2.2f, 1.7f), Say(ActionCatalog.Narrator, "The fever took our little girl at ten to three. I stopped the clock.\n\nMy wife will not believe it. Every night she gets up and looks for her, in every room. Only the wardrobe she never opens.\n\nI hid the doll in the bath, where I would not have to see it. If she had it back in the crib, perhaps she would sleep.").With("name", "A letter"));
            StoryAction[] Wrong() => Steps(Sound("Thud"), Wait(0.5f), Sound("Knock", crib, 1, 0.6f), Do("shake", "strength", "0.4", "seconds", "0.5"), Text("Wrong. In the next room but one, somebody turns over in bed.", 4));
            var safe = Use("The safe", "Try the safe", false, V(-7.6f, 1, -4.3f), V(1.8f, 2.2f, 1.8f), Say(ActionCatalog.Narrator, "The dial is ice cold. What time do you set?",
                Choice("Ten past ten", Wrong()),
                Choice("Ten to three", Sound("Click"), Do("rotate", "what", safeDoor, "by", "0 -105 0", "seconds", "0.9"), Do("give", "item", key.id), Do("objective_done", "text", "Open the safe in the study"), Do("objective_done", "text", "Find a way out"), Wait(0.6f), Do("run", "trigger", wakes.id)),
                Choice("Quarter to one", Wrong()),
                Choice("Leave it")));
            Only(safe, Yes(awake, false));

            // ---- The doll, the crib and the wardrobe ----
            Use("The doll in the bath", "Take the doll", true, V(-2, 1, -5.1f), V(2.2f, 2.2f, 1.7f), Do("hide", "what", dollInBath.id, "style", "Instant"), Do("give", "item", doll.id), Text("She is warm.", 3), Do("objective", "text", "Give the doll back"));
            var give = Steps(Turn(heart, false), Do("attitude", "who", she.id, "fight", "Ignore it"), Do("take", "item", doll.id), Do("show", "what", dollInBath.id, "at", inCrib.id, "style", "Instant"), Do("music", "music", "Lullaby", "volume", "0.6", "seconds", "2"),
                Cutscene(Do("camera", "camera", cribShot.id, "seconds", "1"), Do("behaviour", "who", she.id, "behaviour", "Stand"), Do("teleport", "who", she.id, "to", byCrib.id), Do("expression", "who", she.id, "expression", "Sad"), Wait(2.5f), Say(she.id, "There you are.").With("focus", "Stay"), Wait(1), Do("fade", "to", "White", "seconds", "2.5")).With("skip", "no"),
                Do("end", "name", "Lullaby", "text", "She never looked up again. The front door was open when you reached it, and it had stopped raining.", "mood", "Good"));
            var empty = Text("Empty. The mattress is still warm.", 3);
            Use("The crib", "Look in the crib", false, V(1.35f, 1, -4.9f), V(1.9f, 2.2f, 1.8f), If(Has(doll.id), Steps(If(Yes(awake), give, Steps(Text("Nobody is awake to give it to.", 3)))), Steps(empty)));
            Use("The wardrobe", "Look in the wardrobe", false, V(1.1f, 1, -3.1f), V(1.6f, 2.2f, 1.7f), If(Yes(awake),
                Steps(Say(ActionCatalog.Narrator, "Between the small coats there is just enough room for you.",
                    Choice("Hide", Turn(heart, false), Sound("Door close"), Do("fade", "to", "Black", "seconds", "1.5"), Wait(1.5f), Sound("Heartbeat"), Wait(1.5f), Do("end", "name", "Hide and Seek", "text", "She never looks in here. Nobody does.\n\nAfter a while you stop knocking.", "mood", "Bad")),
                    Choice("Not in there"))),
                Steps(Sound("Click"), Text("Small coats. One hanger is still swinging.", 3.5f))));

            Weapons.Resolve(s, o);
            return s;
        }

        static string Num(float n) => n.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
}
