using System.Collections.Generic;
using UnityEngine;
using static StoryMaker.Make;

namespace StoryMaker
{
    /// <summary>Starting points for new stories.</summary>
    public static class StoryFactory
    {
        public static Story Blank()
        {
            var s = new Story { title = "My Story" };
            var m = CharacterCatalog.BaseMale(); var f = CharacterCatalog.BaseFemale();
            s.characters.Add(m); s.characters.Add(f);
            s.player.design = m.id;
            s.scenes.Add(NewScene("Scene 1"));
            s.startScene = s.scenes[0].id;
            return s;
        }

        public static StoryScene NewScene(string name)
        {
            var sc = new StoryScene { name = name };
            var start = Obj(ObjKind.Marker, "Player Start", Vector3.zero);
            start.marker = new MarkerDef { playerStart = true, color = Hex.Parse("#4ADE80") };
            sc.objects.Add(start);
            return sc;
        }

        /// <summary>A scene that starts out as one of the ready-made <see cref="SetPieces.Places"/>, or empty if there is none by that name.</summary>
        public static StoryScene NewScene(string name, string place)
        {
            var sc = NewScene(name);
            var p = SetPieces.Places.Find(x => x.piece == place);
            if (p == null) return sc;
            p.mood(sc.env);
            sc.objects[0].pos = p.start; sc.objects[0].rot = V(0, p.yaw, 0);
            // Furniture, doors, people and the roof stand on their own so each can be clicked and moved. Walls, floor and lights stay together.
            var shell = SetPieces.AddTo(sc.objects, place, Vector3.zero, 0, 1, "Building");
            foreach (var o in sc.objects) if ((o.kind == ObjKind.Group || o.kind == ObjKind.Character) && o.parent == shell.id) o.parent = "";
            // The shell goes last, so the object list opens with the things worth moving.
            var walls = sc.objects.FindAll(o => o == shell || o.parent == shell.id);
            sc.objects.RemoveAll(walls.Contains); sc.objects.AddRange(walls);
            if (p.backdrop != null) foreach (var (piece, at) in p.backdrop) SetPieces.AddTo(sc.objects, piece, at);
            return sc;
        }

        static SceneObject Marker(string name, Vector3 pos, float yaw = 0) { var o = Obj(ObjKind.Marker, name, pos, V(0, yaw, 0)); o.marker = new MarkerDef(); return o; }
        static SceneObject Cam(string name, Vector3 pos, Vector3 rot, float fov = 45) { var o = Obj(ObjKind.Camera, name, pos, rot); o.camera = new CameraDef { fov = fov }; return o; }
        static SceneObject Actor(CharacterDef d, string name, Vector3 pos, float yaw, string behaviour = "Look at player") { var o = Obj(ObjKind.Character, name, pos, V(0, yaw, 0)); o.actor = new ActorDef { design = d.id, behaviour = behaviour }; return o; }

        /// <summary>A short, complete story that uses most features. Doubles as a tutorial and as the end-to-end test.</summary>
        public static Story Sample()
        {
            var s = new Story { title = "The Last Light", author = "Story Maker", description = "The lighthouse went dark last night. A short sample story with four endings - open it in the editor to see how it works." };

            // ---- Cast ----
            var hero = CharacterCatalog.BaseMale("Wren");
            hero.styles["top"] = "Jacket"; hero.styles["hair"] = "Side part"; hero.styles["shoes"] = "Boots";
            hero.colors["top"] = Hex.Parse("#5B6B4A"); hero.colors["bottom"] = Hex.Parse("#4A4038");
            var mara = CharacterCatalog.BaseFemale("Mara");
            mara.styles["hair"] = "Long"; mara.styles["top"] = "Coat"; mara.styles["shoes"] = "Boots"; mara.nameColor = Hex.Parse("#FFC27A");
            mara.colors["hair"] = Hex.Parse("#A63E1E"); mara.colors["top"] = Hex.Parse("#3E5C76"); mara.sliders["height"] = 0.2f;
            var tobin = CharacterCatalog.BaseMale("Tobin");
            tobin.styles["hair"] = "Curly"; tobin.styles["beard"] = "Full beard"; tobin.styles["top"] = "Long sleeve"; tobin.styles["glasses"] = "Glasses"; tobin.nameColor = Hex.Parse("#9AD0FF");
            tobin.colors["hair"] = Hex.Parse("#A63E1E"); tobin.colors["top"] = Hex.Parse("#C9B27A"); tobin.sliders["build"] = 0.45f; tobin.sliders["belly"] = 0.3f;
            s.characters.AddRange(new[] { hero, mara, tobin });
            s.player.design = hero.id;

            // ---- Things to remember ----
            var kind = new VariableDef { name = "promised to help", type = VarType.YesNo, value = "no" };
            var trust = new VariableDef { name = "trust", type = VarType.Number, value = "0" };
            s.variables.Add(kind); s.variables.Add(trust);
            var key = new ItemDef { name = "Rusty key", description = "It smells of the sea." };
            var lantern = new ItemDef { name = "Lantern", description = "Mara's lantern. Still warm.", color = Hex.Parse("#FFC27A") };
            s.items.Add(key); s.items.Add(lantern);

            var green = NewScene("Harbour Green"); var tower = NewScene("Lamp Room");
            s.scenes.Add(green); s.scenes.Add(tower);
            s.startScene = green.id;
            BuildGreen(s, green, tower, mara, kind, trust, key, lantern);
            BuildTower(tower, tobin, kind, trust, lantern);
            return s;
        }

        static void BuildGreen(Story s, StoryScene sc, StoryScene tower, CharacterDef maraDef, VariableDef kind, VariableDef trust, ItemDef key, ItemDef lantern)
        {
            var o = sc.objects;
            sc.env = new EnvironmentDef { time = 18.2f, sunYaw = -62, clouds = 0.55f, fog = 0.12f, fogColor = Hex.Parse("#D9A98C"), music = "Calm", ambience = "Ocean" };
            o[0].pos = V(0, 0, -14);

            // Set dressing
            SetPieces.AddTo(o, "Cottage", V(-9, 0, 2), 115);
            SetPieces.AddTo(o, "Campfire", V(-2.2f, 0, -3));
            var house = SetPieces.AddTo(o, "Lighthouse", V(7, 0, 12), 200);
            foreach (var (p, x, z, r) in new[] {
                ("Tree", -14f, -6f, 30f), ("Tree", 12f, -4f, 130f), ("Pine tree", -5f, 13f, 0f), ("Pine tree", -9f, 15f, 40f), ("Pine tree", 16f, 6f, 0f), ("Tree", -16f, 9f, 200f), ("Pine tree", 3f, 20f, 10f),
                ("Bush", -5f, -9f, 0f), ("Bush", 5f, -8f, 90f), ("Rocks", 11f, 7f, 20f), ("Rocks", 2f, 16f, 120f), ("Flowers", -4f, -6f, 0f), ("Flowers", 3f, -10f, 45f), ("Barrel", -5.4f, 0f, 1.4f), ("Fence", -7f, -13f, 0f), ("Fence", 8f, -13f, 0f), ("Well", 5f, -1f, 25f) })
                SetPieces.AddTo(o, p, V(x, 0, z), r);
            var sign = SetPieces.AddTo(o, "Signpost", V(2.6f, 0, -7), 170);
            o.Find(x => x.parent == sign.id && x.text != null).text.text = "Lighthouse";
            SetPieces.AddTo(o, "Crate", V(9.8f, 0, 2.4f), 12);
            var crate = SetPieces.AddTo(o, "Crate", V(10.9f, 0, 2.9f), 40, 1, "Loose crate");

            // The locked door. Its group sits on the hinge.
            var fwd = MathX.Euler(0, 200, 0) * V(-0.5f, 0.4f, 2.4f);
            var door = SetPieces.AddTo(o, "Door", house.pos + fwd, 200, 1, "Lighthouse door");

            // Key, hidden until the crate is searched
            var keyObj = Group("Rusty key", V(10.4f, 0.75f, 1.7f)).Hidden();
            o.Add(keyObj);
            o.Add(Shape("Ring", V(0, 0.12f, 0), V(0.16f, 0.03f, 0.16f), "#C9963A", "Plain", V(90, 0, 0), keyObj.id).Shiny(0.7f, 0.9f).Glow(0.4f).Ghost());
            o.Add(Shape("Cylinder", V(0, -0.05f, 0), V(0.03f, 0.22f, 0.03f), "#C9963A", "Plain", default, keyObj.id).Shiny(0.7f, 0.9f).Glow(0.4f).Ghost());
            o.Add(Shape("Cube", V(0.04f, -0.13f, 0), V(0.08f, 0.04f, 0.02f), "#C9963A", "Plain", default, keyObj.id).Shiny(0.7f, 0.9f).Glow(0.4f).Ghost());

            var mara = Actor(maraDef, "Mara", V(-1, 0, -4.4f), 160); o.Add(mara);
            var wide = Cam("Lighthouse shot", V(-6, 2.2f, -8), V(-9, 33, 0), 42); o.Add(wide);
            var atDoor = Marker("At the door", V(house.pos.x, 0, house.pos.z) + MathX.Euler(0, 200, 0) * V(0, 0, 4.2f), 20); o.Add(atDoor);
            var byCrate = Marker("By the crate", V(9.4f, 0, 0.9f), 40); o.Add(byCrate);

            // ---- Triggers ----
            o.Add(Trigger("Opening", TriggerWhen.SceneStarts, V(-3, 0.5f, -15), Vector3.one,
                Do("title", "title", "The Last Light", "sub", "A short story", "seconds", "3"),
                Do("subtitle", "text", "Someone is waiting by the fire.", "seconds", "4"),
                Do("objective", "text", "Talk to the woman by the fire")));

            var follow = Trigger("Mara points the way", TriggerWhen.OnlyWhenCalled, V(-1, 0.5f, -2), Vector3.one,
                Do("anim", "who", mara.id, "anim", "Point", "seconds", "3"),
                Cutscene(
                    Do("camera", "camera", wide.id, "seconds", "1.5", "bars", "yes"),
                    Do("wait", "seconds", "2")).With("seconds", "1"),
                Do("objective", "text", "Find a way into the lighthouse"));
            o.Add(follow);

            var talk = Trigger("Talk to Mara", TriggerWhen.Interact, V(-1, 1, -4.6f), V(3, 2.4f, 3),
                Do("objective_done", "text", "Talk to the woman by the fire"),
                Say(mara.id, "You saw it too, didn't you? The light went out last night.\n\nMy brother Tobin went up to fix it. He hasn't come back.",
                    Choice("I'll go and find him.",
                        Do("set", "var", kind.id, "value", "yes"),
                        Do("set", "var", trust.id, "op", "+", "value", "2"),
                        Do("expression", "who", mara.id, "expression", "Happy"),
                        Say(mara.id, "Thank you. Take my lantern. The key is lost, but he always kept a spare near the crates.").With("expression", "Happy"),
                        Do("give", "item", lantern.id), Do("run", "trigger", follow.id)),
                    Choice("What's in it for me?",
                        Do("set", "var", trust.id, "op", "-", "value", "1"),
                        Say(mara.id, "...A clear conscience? The spare key is by the crates. Do what you like.").With("expression", "Angry").With("anim", "Arms crossed"),
                        Do("run", "trigger", follow.id)),
                    Choice("I should leave. This isn't my problem.",
                        Say(mara.id, "Then go. The road is behind you.").With("expression", "Sad").With("anim", "Shake head"),
                        Do("fade", "to", "Black", "seconds", "2"),
                        Do("end", "name", "Not My Problem", "text", "You never found out what happened to the light.", "mood", "Neutral"))).With("focus", "Over shoulder"));
            talk.trigger.prompt = "Talk";
            o.Add(talk);

            var search = Trigger("Search the crate", TriggerWhen.Interact, V(10.3f, 1, 2.1f), V(3.8f, 2.2f, 3.8f),
                Do("anim", "who", ActionCatalog.Player, "anim", "Pick up", "seconds", "1.6", "wait", "yes"),
                Do("move", "what", crate.id, "by", "0.9 0 0.6", "seconds", "0.8"),
                Do("show", "what", keyObj.id, "style", "Pop in"),
                Do("effect", "effect", "Sparkles", "at", keyObj.id, "seconds", "1.5"),
                Do("motion", "what", keyObj.id, "motion", "Spin"),
                Do("sound", "sound", "Chime"),
                Do("wait", "seconds", "1.2"),
                Do("give", "item", key.id),
                Do("hide", "what", keyObj.id, "style", "Pop out"));
            search.trigger.prompt = "Search";
            o.Add(search);

            var doorTrigger = Trigger("Lighthouse door", TriggerWhen.Interact, atDoor.pos + V(0, 1, 0), V(3, 2.4f, 3),
                If(Has(key.id), new[]
                {
                    Do("take", "item", key.id),
                    Do("sound", "sound", "Door open"),
                    Do("rotate", "what", door.id, "by", "0 -100 0", "seconds", "1.4"),
                    Do("objective_done", "text", "Find a way into the lighthouse"),
                    Do("scene", "scene", tower.id, "fade", "Black"),
                }, new[]
                {
                    Do("sound", "sound", "Knock"),
                    Do("subtitle", "text", "Locked. There must be a key somewhere.", "seconds", "3", "wait", "yes"),
                }));
            doorTrigger.trigger.once = false; doorTrigger.trigger.prompt = "Open door";
            o.Add(doorTrigger);
        }

        static void BuildTower(StoryScene sc, CharacterDef tobinDef, VariableDef kind, VariableDef trust, ItemDef lantern)
        {
            var o = sc.objects;
            sc.env = new EnvironmentDef { time = 23.2f, clouds = 0.8f, weather = "Storm", ground = false, music = "Mystery", ambience = "Wind" };
            o[0].pos = V(0, 0.1f, -4.2f);
            o.Add(Shape("Cylinder", V(0, 0, 0), V(12, 0.2f, 12), "#8A6B4C", "Planks", default, "", "Floor"));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30; var p = MathX.Euler(0, a, 0) * V(0, 1.7f, 5.8f);
                o.Add(Shape(i % 3 == 1 ? "Wall with window" : "Wall", p, V(3.2f, 3.4f, 0.25f), "#D8D0C0", "Bricks", V(0, a, 0)));
            }
            o.Add(Shape("Cone", V(0, 4.6f, 0), V(13, 2.4f, 13), "#8C4A3A", "Shingles", default, "", "Roof"));
            var lampBase = Group("Great lamp", V(0, 0.1f, 1)); o.Add(lampBase);
            o.Add(Shape("Cylinder", V(0, 0.4f, 0), V(1.8f, 0.8f, 1.8f), "#4A4D52", "Metal", default, lampBase.id).Shiny(0.6f, 0.7f));
            var glass = Shape("Crystal", V(0, 1.6f, 0), V(1.1f, 1.7f, 1.1f), "#BFE3F0", "Plain", default, lampBase.id, "Lamp glass").Shiny(0.95f).Glow(0.05f); o.Add(glass);
            var beam = Make.Light(V(0, 2.2f, 0), "#FFE9B0", 0, 16, lampBase.id); beam.name = "Lamp light"; o.Add(beam);
            o.Add(Make.Light(V(-3.2f, 2.6f, -1.8f), "#9CC0F0", 5, 11)); o.Add(Make.Light(V(3.3f, 1.9f, -2.4f), "#FFB469", 4, 8));
            SetPieces.AddTo(o, "Crate", V(-3.6f, 0.1f, 2.6f), 20); SetPieces.AddTo(o, "Barrel", V(3.7f, 0.1f, 2.7f)); SetPieces.AddTo(o, "Bookshelf", V(4.5f, 0.1f, -1.4f), -90);

            var tobin = Actor(tobinDef, "Tobin", V(2.2f, 0.1f, 1.8f), 215).Hidden(); tobin.actor.expression = "Scared"; o.Add(tobin);
            var shot = Cam("Tobin shot", V(0.9f, 1.65f, -2.3f), V(4, 18, 0), 38); o.Add(shot);

            o.Add(Trigger("Something moves", TriggerWhen.PlayerEnters, V(0, 1, -1.4f), V(7, 2, 1.6f),
                Do("sound", "sound", "Thunder"),
                Do("shake", "strength", "0.6"),
                Do("show", "what", tobin.id, "style", "Puff of smoke"),
                Do("camera", "camera", shot.id, "seconds", "0", "bars", "yes", "look", tobin.id),
                Say(tobin.id, "Stay back! Don't light it. Something out there comes when the light is on.").With("expression", "Scared").With("anim", "Scared"),
                Do("camera_back", "seconds", "0.6"),
                TobinChoice(kind, trust, lantern, tobin, lampBase, glass, beam)));
        }

        /// <summary>
        /// A drive through the neon street to the alley where Nyx waits, smoking. Park, get out, talk to her, and leave with or without her.
        /// </summary>
        public static Story SmokeBreak()
        {
            var s = new Story { title = "Smoke Break", author = "Story Maker", description = "Drive through the rain, park by the alley, and hear what the woman with the cigarette wants. Three endings." };
            var hero = CharacterCatalog.BaseMale("Kade");
            hero.styles["top"] = "Jacket"; hero.styles["hair"] = "Side part"; hero.styles["shoes"] = "Boots"; hero.nameColor = Hex.Parse("#6FE6F2");
            hero.colors["top"] = Hex.Parse("#20303A"); hero.colors["bottom"] = Hex.Parse("#1C1E26"); hero.colors["hair"] = Hex.Parse("#1D1A1C");
            s.characters.Add(hero); s.player.design = hero.id;
            var chip = new ItemDef { name = "Data chip", description = "Still warm from her pocket. It hums a little.", color = Hex.Parse("#6FE6F2") }; s.items.Add(chip);
            var rides = new VariableDef { name = "she comes along", type = VarType.YesNo, value = "no" }; var ready = new VariableDef { name = "ready to go", type = VarType.YesNo, value = "no" };
            s.variables.Add(rides); s.variables.Add(ready);

            var sc = NewScene("Neon street", "Neon street"); s.scenes.Add(sc); s.startScene = sc.id;
            Weapons.Resolve(s, sc.objects);
            var o = sc.objects; var she = o.Find(x => x.name == "Woman smoking");
            // The player's side of the street is kept free of traffic.
            foreach (var x in o.FindAll(x => x.name == "Car driving by" && x.pos.z > 0)) o.RemoveAll(y => y == x || y.parent == x.id);

            // ---- The player's car, a few blocks away and facing the alley ----
            o[0].pos = V(112, 0.06f, 3.6f); o[0].rot = V(0, -90, 0);
            int first = o.Count; var car = SetPieces.AddTo(o, "Neon car", V(112, 0.06f, 1.7f), -90, 1, "Your car");
            for (int i = first; i < o.Count; i++)
            {
                var c = Hex.Parse("#6FE6F2");
                if (o[i].light != null) o[i].light.color = c;
                else if (o[i].shape != null && (o[i].name == "Light strip" || o[i].name == "Hubs" || o[i].name == "Underglow")) { c.a = o[i].shape.surface.color.a; o[i].shape.surface.color = c; }
            }
            foreach (int k in new[] { -1, 1 }) { var beam = Make.Light(V(0.62f * k, 0.72f, 2.2f), "#DFF3FF", 14, 34, car.id); beam.name = "Headlight"; beam.light.spot = true; beam.light.angle = 58; beam.rot = V(5, 3 * k, 0); o.Add(beam); }
            o.Add(Shape("Flat panel", V(0, 0.012f, 7.4f), V(5.4f, 0.004f, 11), "#DFF3FF58", "Soft spot", default, car.id, "Headlight beam").Shiny(0.9f).Glow(0.5f).Ghost());
            var seat = Marker("Passenger door", V(1.75f, 0.1f, 0.2f), -90); seat.parent = car.id; o.Add(seat);

            // ---- Where to park ----
            var bay = Group("Parking bay", V(6.6f, 0.07f, 3.1f)); o.Add(bay);
            foreach (int k in new[] { -1, 1 })
            {
                o.Add(Shape("Cube", V(0, 0, 1.35f * k), V(6.4f, 0.02f, 0.08f), "#B8FF5C", "Plain", default, bay.id, "Bay line").Glow(2.4f).Ghost());
                o.Add(Shape("Cube", V(3.2f * k, 0, 0), V(0.08f, 0.02f, 2.78f), "#B8FF5C", "Plain", default, bay.id, "Bay line").Glow(2.4f).Ghost());
            }
            var sign = Obj(ObjKind.Text, "Park here", V(0, 2.7f, 0.2f), V(0, 90, 0), bay.id); sign.text = new TextDef { text = "PARK", size = 0.8f, color = Hex.Parse("#B8FF5C") }; o.Add(sign);

            var alley = Cam("Alley shot", V(0.95f, 1.5f, 7.7f), V(-1, -44, 0), 34); o.Add(alley);

            // ---- What happens ----
            o.Add(Trigger("Opening", TriggerWhen.SceneStarts, V(112, 1, 6.2f), Vector3.one,
                Do("drive", "do", "Get in", "what", car.id),
                Do("title", "title", "Smoke Break", "sub", "\"The alley by the arcade. Come alone.\"", "seconds", "3"),
                Do("objective", "text", "Park by the alley")));

            var arrive = Trigger("At the bay", TriggerWhen.PlayerEnters, bay.pos + V(1, 1.2f, 0), V(9, 2.6f, 3.6f), Do("subtitle", "text", "This is the place. Stop here and get out.", "seconds", "4"));
            arrive.trigger.conditions.Add(new Condition { kind = CondKind.Driving, target = car.id }); o.Add(arrive);

            // It runs as soon as the player stands in the area without the car.
            var parked = Trigger("Out of the car", TriggerWhen.PlayerEnters, V(4, 1.6f, 2.4f), V(26, 3.6f, 13),
                Do("hide", "what", bay.id), Do("objective_done", "text", "Park by the alley"),
                Cutscene(
                    Do("camera", "camera", alley.id, "seconds", "1.4", "look", she.id), Do("wait", "seconds", "2.4")).With("seconds", "0.8"),
                Do("objective", "text", "Talk to the woman in the alley"));
            parked.trigger.conditions.Add(new Condition { kind = CondKind.Driving, value = "no" }); o.Add(parked);

            var handover = Trigger("The chip", TriggerWhen.OnlyWhenCalled, V(-0.4f, 1, 14.5f), Vector3.one,
                Do("sound", "sound", "Chime", "volume", "0.5"), Do("give", "item", chip.id), Do("objective_done", "text", "Talk to the woman in the alley"),
                Say(she.id, "Everything they did to this city is on there. Drive until the lights stop. Don't look at it, and don't stop for anyone.",
                    Choice("Come with me. There's a free seat.",
                        Do("set", "var", rides.id, "value", "yes"),
                        Say(she.id, "...You're either kind or stupid. Fine. Let me put this out.").With("expression", "Happy"),
                        Do("walk", "who", she.id, "to", seat.id, "speed", "Walk", "wait", "yes"),
                        Do("sound", "sound", "Door close", "at", seat.id), Do("hide", "what", she.id),
                        Do("set", "var", ready.id, "value", "yes"), Do("objective", "text", "Get back in the car and drive out of the city")),
                    Choice("And you?",
                        Say(she.id, "Me? I'm going to finish my smoke. Go."),
                        Do("set", "var", ready.id, "value", "yes"), Do("objective", "text", "Get back in the car and drive out of the city"))).With("focus", "Close-up"));
            o.Add(handover);

            var talk = Trigger("Talk to her", TriggerWhen.Interact, V(-1.1f, 1.2f, 10.6f), V(3, 2.4f, 3.4f),
                Say(she.id, "Nice parking. The whole street heard you.",
                    Choice("You said the alley. I'm here.",
                        Say(she.id, "So you are. I had a bet with myself that you'd drive straight past."),
                        Do("run", "trigger", handover.id)),
                    Choice("Those things will kill you.",
                        Say(she.id, "Get in line. There are four people on this street who want to do it faster.").With("expression", "Happy"),
                        Do("run", "trigger", handover.id)),
                    Choice("Sorry. Wrong alley.",
                        Say(she.id, "Sure it is. Mind the puddle."),
                        Do("fade", "to", "Black", "seconds", "1.6"),
                        Do("end", "name", "Wrong Alley", "text", "You drove home and slept badly. In the morning the arcade was gone, and nobody remembered it.", "mood", "Neutral"))).With("focus", "Over shoulder"));
            talk.trigger.prompt = "Talk"; o.Add(talk);

            var away = Trigger("Out of the city", TriggerWhen.OnlyWhenCalled, V(-108, 1, 0), Vector3.one,
                Do("objective_done", "text", "Get back in the car and drive out of the city"),
                If(Is(rides.id, "yes"), new[]
                {
                    Do("subtitle", "text", "\"Mind if I smoke?\"", "seconds", "2.5", "wait", "yes"), Do("fade", "to", "Black", "seconds", "2"),
                    Do("end", "name", "Passenger Seat", "text", "She opened the window a finger wide and let the rain in. Behind you the city went out, one tower at a time.", "mood", "Good")
                }, new[]
                {
                    Do("subtitle", "text", "In the mirror, one small red light. Then none.", "seconds", "2.5", "wait", "yes"), Do("fade", "to", "Black", "seconds", "2"),
                    Do("end", "name", "Special Delivery", "text", "The chip reached the coast by morning. Nobody ever asked who had carried it there, or who had waited in the rain.", "mood", "Secret")
                }));
            o.Add(away);
            foreach (var (name, x) in new[] { ("West end", -104f), ("East end", 118f) })
            {
                var end = Trigger(name, TriggerWhen.PlayerEnters, V(x, 1.5f, 0), V(5, 5, 14), Do("run", "trigger", away.id));
                end.trigger.conditions.Add(Is(ready.id, "yes")); end.trigger.conditions.Add(new Condition { kind = CondKind.Driving, target = car.id }); o.Add(end);
            }
            return s;
        }

        static StoryAction TobinChoice(VariableDef kind, VariableDef trust, ItemDef lantern, SceneObject tobin, SceneObject lamp, SceneObject glass, SceneObject beam)
        {
            var light = Choice("Ships will crash without it. I'm lighting it.",
                Do("walk", "who", tobin.id, "to", lamp.id, "speed", "Walk", "wait", "no"),
                Do("light", "light", beam.id, "intensity", "9", "color", "#FFE9B0", "seconds", "2"),
                Do("paint", "what", glass.id, "color", "#FFF2C9", "glow", "4", "seconds", "2"),
                Do("motion", "what", lamp.id, "motion", "Spin", "speed", "0.5"),
                Do("sound", "sound", "Magic"), Do("wait", "seconds", "2.5"),
                If(Is(trust.id, "1", CondOp.GreaterOrEqual), new[]
                {
                    Say(tobin.id, "...Nothing came. It was only ever the storm. Mara sent you, didn't she?").With("expression", "Happy"),
                    Do("time", "hour", "7", "seconds", "4"), Do("weather", "weather", "Clear"), Do("wait", "seconds", "3"),
                    Do("end", "name", "The Light Returns", "text", "Two boats made it home that night. Tobin made breakfast.", "mood", "Good")
                }, new[]
                {
                    Do("sound", "sound", "Scare"), Do("shake", "strength", "2"), Do("fade", "to", "White", "seconds", "0.6"),
                    Do("end", "name", "It Saw You", "text", "You were in such a hurry to be paid that you never asked what \"it\" was.", "mood", "Bad")
                }));
            var gift = Choice("Mara gave me her lantern. Let's go home.",
                Do("take", "item", lantern.id),
                Say(tobin.id, "She did? ...All right. All right, let's go.").With("expression", "Happy").With("anim", "Nod"),
                Do("fade", "to", "Black", "seconds", "1.5"),
                Do("end", "name", "Home by Lantern", "text", "You walked down together. Behind you, the tower stayed dark.", "mood", "Secret"));
            gift.conditions.Add(Has(lantern.id));                 // only offered if you promised to help
            return Say(tobin.id, "Please. Just leave it dark.", light, gift).With("expression", "Scared").With("focus", "Close-up");
        }
    }
}
