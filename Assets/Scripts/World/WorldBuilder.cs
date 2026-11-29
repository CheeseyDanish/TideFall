// TideWall 3D — generates the level: ground, sea, the wall (breachable sections), the Nuclear Sand Powerplant, town
// stalls, the keep, lights, clouds and beach decoration. Layout constants are in Arena.cs.
//
// Saltmarrow is laid out as one place: the Wall Road runs behind the wall from gate to gate; the High Street climbs
// from the bell to the keep; the market square opens off both, its stalls facing the wall; the powerplant has its own
// paved yard. Houses close the town in at the back (a second row past the bounds makes the skyline). Out on the sand a
// boardwalk leads from each sally port, palm groves and rock headlands bookend the beach, picnickers keep to the west
// and the lifeguard to the east, the boats are pulled up at the tide line, and a pier and the lighthouse mark the two
// points. The middle of the beach stays open: that's where the fighting is.
// It runs in the editor (TideWall → Rebuild World In Scene), which saves the result into the TideWall scene; from then
// on the scene is the level and can be edited in Unity like any other.
using System.Collections.Generic;
using UnityEngine;

namespace TideWall
{
    public static class WorldBuilder
    {
        static readonly Color Sand = new(.93f, .82f, .6f), WetSand = new(.7f, .58f, .41f), Seabed = new(.5f, .45f, .35f), Cobble = new(.52f, .5f, .46f), Grass = new(.42f, .58f, .3f),
                              Flag = new(.66f, .63f, .58f), FlagD = new(.6f, .57f, .52f), Kerb = new(.42f, .4f, .37f), Yard = new(.72f, .7f, .64f),
                              Hazard = new(.88f, .72f, .2f), Plank = new(.62f, .44f, .27f), PlankD = new(.5f, .34f, .2f), LampLight = new(1, .78f, .45f);

        public static World Build(Transform parent)
        {
            var root = new GameObject("World");
            if (parent != null) root.transform.SetParent(parent, false);
            var world = root.AddComponent<World>();
            var t = root.transform;
            var db = GameDatabase.Load();

            // --- sun
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(t, false);
            world.sun = sunGo.AddComponent<Light>();
            world.sun.type = LightType.Directional;
            world.sun.shadows = LightShadows.Soft;
            world.sun.shadowStrength = .8f;

            // --- ground: town (cobbles + grass), dry sand, wet sand (glossy), sloping seabed
            Strip(t, "Grass", -140, 140, -70, -24, Grass);
            Strip(t, "Town", -140, 140, -24, -1, Cobble);
            Strip(t, "Beach", -140, 140, -1, Arena.ShoreZ - 6, Sand);
            Strip(t, "WetSand", -140, 140, Arena.ShoreZ - 6, Arena.ShoreZ + .5f, WetSand, smooth: .45f);
            Strip(t, "Seabed", -140, 140, Arena.ShoreZ + .5f, 190, Seabed, 3f);
            Water.Build(t, new Rect(-140, Arena.ShoreZ - 3, 280, 150), 2.5f);

            // --- the wall: sections with their own HP (breachable); sally ports for players
            var wallGo = new GameObject("Wall");
            wallGo.transform.SetParent(t, false);
            world.wall = wallGo.AddComponent<Wall>();
            for (float x = -Arena.WallHalfLength + Arena.SegmentLength / 2; x < Arena.WallHalfLength; x += Arena.SegmentLength)
            {
                if (Arena.IsGap(x))
                {
                    // A gatehouse over the sally port keeps the wall one piece; its pillars are solid, the arch is open
                    var gate = ModelFactory.Spawn("WallGate", wallGo.transform, new Vector3(x, 0, Arena.WallZ));
                    // Banners with the town's Crest, both ways
                    var gb = ModelFactory.Bounds(gate.root);
                    Glyphs.DecalOn(gate.root.transform, "crest", new Vector3(x, gb.max.y - .75f, gb.max.z + .03f), Vector3.forward, .9f, new Color(.8f, .14f, .1f, .95f));
                    Glyphs.DecalOn(gate.root.transform, "crest", new Vector3(x, gb.max.y - .75f, gb.min.z - .03f), Vector3.back, .9f, new Color(.8f, .14f, .1f, .95f));
                    foreach (float px in new[] { -1.71f, 1.71f }) Solid(gate.root, new Vector3(px, 1.45f, 0), new Vector3(.62f, 2.9f, 1.34f));
                    Prop(wallGo.transform, "Crate", new Vector3(x - 2.6f, 0, -1.4f), 20);
                    Prop(wallGo.transform, "Barrel", new Vector3(x + 2.6f, 0, -1.5f), 0, solid: new Vector3(.7f, .9f, .7f));
                    continue;
                }
                var seg = ModelFactory.Spawn("WallSegment", wallGo.transform, new Vector3(x, 0, Arena.WallZ));
                var col = Solid(seg.root, new Vector3(0, 1.4f, 0), new Vector3(Arena.SegmentLength, 2.8f, 1f));
                world.wall.Add(seg.root.transform, col, db.wallSegmentHp);
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                var tower = ModelFactory.Spawn("Tower", wallGo.transform, new Vector3(sx * (Arena.WallHalfLength + 2), 0, 0));
                Solid(tower.root, new Vector3(0, 2, 0), new Vector3(2.4f, 4, 2.4f));
            }

            // --- the Nuclear Sand Powerplant, centre of town
            world.plant = PowerPlant.Build(t, Arena.PlantPos, db.plantMaxHp);
            // The town's Crest on its landward side. On the side facing the sea, faint in the core's glow: the whole Spiral
            var pb = ModelFactory.Bounds(world.plant.gameObject);
            Glyphs.DecalOn(world.plant.transform, "crest", new Vector3(pb.center.x, pb.min.y + pb.size.y * .45f, pb.min.z - .04f), Vector3.back, 1.8f, new Color(.75f, .12f, .1f, .9f));
            Glyphs.DecalOn(world.plant.transform, "spiral", new Vector3(pb.center.x, pb.min.y + pb.size.y * .55f, pb.max.z + .04f), Vector3.forward, 1.6f, new Color(.45f, 1f, .6f, .45f), glow: true);

            // --- town: stalls face the camera (toward -Z)
            var town = new GameObject("Town").transform;
            town.SetParent(t, false);
            Interactable.Add<ShopKiosk>(Prop(town, "ShopKiosk", new Vector3(-12, 0, -8), 180, solid: new Vector3(2.4f, 2, 1)), "SHOP", 3.2f);
            Interactable.Add<Fishmonger>(Prop(town, "FishmongerCart", new Vector3(-20, 0, -12), 180, solid: new Vector3(2.2f, 2, 1)), "FISHMONGER", 2.8f);
            Interactable.Add<HotdogStand>(Prop(town, "HotdogStand", new Vector3(4, 0, -9), 180, solid: new Vector3(2, 2, 1.2f)), "HOTDOGS", 3.6f);
            // The people behind the stalls (stalls face the camera, toward -Z, so they stand on the far side)
            world.chef = Vendor.Create(town, "VendorChef", new Vector3(4, 0, -10.6f), 180, db.chefLines);
            world.fishmonger = Vendor.Create(town, "VendorFish", new Vector3(-20, 0, -13.6f), 180, db.fishmongerLines);
            // The Lucky Barnacle: the casino booth on the west side of town, its counter toward the beach, and the crab behind it
            Interactable.Add<CasinoBooth>(Prop(town, "CasinoBooth", new Vector3(-30, 0, -10), 0, solid: new Vector3(3, 2.2f, 1.4f)), "CASINO", 3.6f);
            world.casinoCrab = Vendor.Create(town, "VendorCrab", new Vector3(-30, 0, -11.4f), 0, Casino.CrabLines);
            // Two Tide Machines (slot machines) on either side of the booth
            foreach (float sx in new[] { -1f, 1f })
                Interactable.Add<SlotMachineProp>(Prop(town, "SlotMachine", new Vector3(-30 + sx * 3.4f, 0, -10.2f), -sx * 12, solid: new Vector3(1, 2.4f, .8f)), "", 2.2f);
            Interactable.Add<ReadyBell>(Prop(town, "Bell", new Vector3(0, 0, -4), 0, solid: new Vector3(1.5f, 2.6f, .4f)), "READY BELL", 2.8f);

            // --- lights: torches along the back of the wall and flanking each gate's boardwalk; street lamps in town
            foreach (var p in new[] { new Vector3(-36, 0, -1.4f), new Vector3(-12, 0, -1.4f), new Vector3(12, 0, -1.4f), new Vector3(36, 0, -1.4f),
                                      new Vector3(-25.4f, 0, 2.4f), new Vector3(-18.6f, 0, 2.4f), new Vector3(18.6f, 0, 2.4f), new Vector3(25.4f, 0, 2.4f) })
            {
                var torch = ModelFactory.Spawn("Torch", town, p);
                var l = new GameObject("TorchLight").AddComponent<Light>();
                l.transform.SetParent(torch.root.transform, false);
                l.transform.localPosition = new Vector3(0, 2.3f, 0);
                l.type = LightType.Point; l.range = 12; l.color = new Color(1, .62f, .3f); l.shadows = LightShadows.None;
                world.torches.Add(l);
            }
            Streets(t);
            Houses(t);
            TownDressing(town, world);
            // The keep behind the town: its upper room is the main menu's view out to sea
            world.keep = ModelFactory.Spawn("Keep", t, new Vector3(0, 0, -27.5f));
            var kb = ModelFactory.Bounds(world.keep.root);
            Glyphs.DecalOn(world.keep.root.transform, "crest", new Vector3(kb.center.x - 6, kb.min.y + kb.size.y * .6f, kb.max.z + .04f), Vector3.forward, 2.4f, new Color(.8f, .14f, .1f, .9f));
            Solid(world.keep.root, new Vector3(0, 6.7f, -5f), new Vector3(22, 13.4f, 11.2f));
            foreach (var s in new[] { "TorchL", "TorchR", "Candle" })
                if (world.keep.Sockets.TryGetValue(s, out var sock))
                {
                    var l = new GameObject(s + "Light").AddComponent<Light>();
                    l.transform.SetParent(sock, false);
                    l.type = LightType.Point; l.color = new Color(1, .65f, .35f); l.shadows = LightShadows.None;
                    l.range = s == "Candle" ? 3 : 9; l.intensity = s == "Candle" ? 1.5f : 5;
                }
            var lh = ModelFactory.Spawn("Lighthouse", t, new Vector3(-58, 0, -4));
            world.lighthouseLamp = new GameObject("Beam").transform;
            world.lighthouseLamp.SetParent(lh.root.transform, false);
            world.lighthouseLamp.localPosition = new Vector3(0, 10.2f, 0);
            world.lighthouseBeam = world.lighthouseLamp.gameObject.AddComponent<Light>();
            world.lighthouseBeam.type = LightType.Spot; world.lighthouseBeam.spotAngle = 22; world.lighthouseBeam.range = 120;
            world.lighthouseBeam.color = new Color(1, .95f, .8f); world.lighthouseBeam.shadows = LightShadows.None;

            var deco = Beach(t);
            // Shells, starfish and kelp along the tide line (scenery only)
            var rng = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                string m = i % 3 == 0 ? "Starfish" : i % 3 == 1 ? "Shell" : "Kelp";
                float x = (float)(rng.NextDouble() * 96 - 48);
                float z = m == "Kelp" ? Arena.ShoreZ + 14 + (float)rng.NextDouble() * 30 : Arena.ShoreZ - 9 + (float)rng.NextDouble() * 9;
                // Kelp stays under the surface: sized to the depth where it grows
                float size = m == "Kelp" ? Mathf.Clamp(Arena.Depth(new Vector3(x, 0, z)) / 3.6f, .3f, 1.4f) * (.7f + .3f * (float)rng.NextDouble()) : 1.2f;
                var mi = ModelFactory.Spawn(m, deco, new Vector3(x, Arena.GroundY(z), z), size);
                mi.root.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0);
                foreach (var r in mi.Renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Clouds drifting high over the sea
            for (int i = 0; i < 14; i++)
            {
                var c = ModelFactory.Spawn("Cloud", t, new Vector3((float)(rng.NextDouble() * 440 - 220), 55 + (float)rng.NextDouble() * 25, 60 + (float)rng.NextDouble() * 150),
                                           1.5f + (float)rng.NextDouble() * 2);
                foreach (var r in c.Renderers) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                world.clouds.Add(new Level.Cloud { t = c.root.transform, speed = 1.5f + (float)rng.NextDouble() * 2 });
            }

            // --- invisible bounds for players
            var bounds = new GameObject("Bounds").transform;
            bounds.SetParent(t, false);
            Solid(bounds.gameObject, new Vector3(-Arena.BoundX - .5f, 2, 15), new Vector3(1, 4, 80));
            Solid(bounds.gameObject, new Vector3(Arena.BoundX + .5f, 2, 15), new Vector3(1, 4, 80));
            Solid(bounds.gameObject, new Vector3(0, 2, Arena.MinZ - .5f), new Vector3(110, 4, 1));
            Solid(bounds.gameObject, new Vector3(0, 2, Arena.MaxZ + .5f), new Vector3(110, 4, 1));
            return world;
        }

        // ------------------------------------------------------------------ the town
        /// <summary>Paving: the Wall Road, the High Street, the market square (flagstones in two tones, kerbed), the
        /// powerplant's yard (hazard-striped edge), the lane to it, and a plank boardwalk out through each sally port.</summary>
        static void Streets(Transform t)
        {
            var streets = new GameObject("Streets").transform;
            streets.SetParent(t, false);
            var road = new Rect(-44, -3.8f, 88, 2.8f);
            var high = new Rect(-2.2f, -27f, 4.4f, 23.2f);
            var square = new Rect(-26, -14, 32, 10.2f);
            var yard = new Rect(9, -21, 16, 12);
            var lane = new Rect(2.2f, -16, 6.8f, 3);
            Quads(streets, "Market Square", new[] { square }, Flag, .012f);
            var tiles = new List<Rect>();
            for (float x = square.xMin; x < square.xMax - .1f; x += 2)
                for (float z = square.yMin; z < square.yMax - .1f; z += 2)
                    if ((Mathf.RoundToInt(x / 2) + Mathf.RoundToInt(z / 2)) % 2 == 0) tiles.Add(new Rect(x + .06f, z + .06f, 1.88f, Mathf.Min(1.88f, square.yMax - z - .06f)));
            Quads(streets, "Square Tiles", tiles, FlagD, .016f);
            Quads(streets, "Wall Road", new[] { road }, Flag, .02f);
            Quads(streets, "High Street", new[] { high, lane }, Flag, .022f);
            Quads(streets, "Kerbs", new[] { new Rect(road.xMin, road.yMin - .2f, road.width, .2f), new Rect(high.xMin - .2f, high.yMin, .2f, square.yMin - high.yMin),
                                            new Rect(high.xMax, high.yMin, .2f, lane.yMin - high.yMin), new Rect(high.xMax, lane.yMax, .2f, road.yMin - lane.yMax),
                                            new Rect(square.xMin - .2f, square.yMin, .2f, square.height), new Rect(square.xMin, square.yMin - .2f, square.width, .2f) }, Kerb, .026f);
            Quads(streets, "Plant Yard", new[] { yard }, Yard, .014f);
            Quads(streets, "Yard Stripes", Stripes(yard, .35f), Hazard, .018f);
            // The boardwalks: planks across the way, from the Wall Road through each gate and down onto the sand
            foreach (float gx in Arena.GapCentres)
            {
                var planks = new List<Rect>();
                var dark = new List<Rect>();
                int n = 0;
                for (float z = -1f; z < 10; z += .5f, n++) (n % 3 == 0 ? dark : planks).Add(new Rect(gx - 1.3f, z, 2.6f, .44f));
                Quads(streets, "Boardwalk", planks, Plank, .03f);
                Quads(streets, "Boardwalk Dark", dark, PlankD, .03f);
            }
        }

        /// <summary>A border of short stripes around a rectangle (the plant yard's hazard edge).</summary>
        static List<Rect> Stripes(Rect r, float w)
        {
            var list = new List<Rect>();
            for (float x = r.xMin; x < r.xMax - .5f; x += 1.2f) { list.Add(new Rect(x, r.yMin, .6f, w)); list.Add(new Rect(x, r.yMax - w, .6f, w)); }
            for (float z = r.yMin + 1.2f; z < r.yMax - 1.2f; z += 1.2f) { list.Add(new Rect(r.xMin, z, w, .6f)); list.Add(new Rect(r.xMax - w, z, w, .6f)); }
            return list;
        }

        /// <summary>Houses close the town in: a row along the back edge (solid), one at each end, and a second row past the
        /// bounds for the skyline. Never in front of the keep's window (the main menu looks out through it).</summary>
        static void Houses(Transform t)
        {
            var houses = new GameObject("Houses").transform;
            houses.SetParent(t, false);
            var size = new Dictionary<string, Vector3> { ["HouseA"] = new(5.2f, 5.6f, 4.6f), ["HouseB"] = new(5.2f, 5.6f, 4.6f), ["HouseC"] = new(6.2f, 3f, 4.8f), ["HouseD"] = new(3.6f, 8.2f, 4.2f) };
            void House(string m, float x, float z, float yaw, bool solid = true) => Prop(houses, m, new Vector3(x, 0, z), yaw, solid ? size[m] : null);
            // The back row, facing the wall (west of the keep, then east of the plant's yard)
            House("HouseA", -44.5f, -20.6f, 0); House("HouseD", -39.2f, -20.6f, 0); House("HouseB", -34f, -20.6f, 0);
            House("HouseC", -27.6f, -20.6f, 0); House("HouseD", -22.4f, -20.6f, 0); House("HouseA", -17.2f, -20.6f, 0);
            House("HouseB", 29f, -20.6f, 0); House("HouseD", 34.2f, -20.6f, 0); House("HouseA", 39.4f, -20.6f, 0); House("HouseC", 45.4f, -20.6f, 0);
            // The ends of town, facing in
            House("HouseC", -46.2f, -10f, 90); House("HouseB", 44.6f, -9.4f, -90);
            // The skyline beyond the bounds (no colliders: nobody can reach them)
            float[] back = { -45, -39.5f, -34, -28.5f, -23, -17.5f, 17.5f, 23, 28.5f, 34, 39.5f, 45 };
            string[] kinds = { "HouseD", "HouseB", "HouseA", "HouseD", "HouseC", "HouseB" };
            for (int i = 0; i < back.Length; i++) House(kinds[i % kinds.Length], back[i], -27.8f - (i % 2) * .8f, 0, solid: false);
        }

        /// <summary>What makes the streets lived in: lamps up the High Street and around the square (lit at night), bunting,
        /// benches, planters, the well, a signpost at the bell, the fishmonger's gear behind his cart, the plant yard's
        /// drums and crates.</summary>
        static void TownDressing(Transform town, World world)
        {
            void Lamp(Vector3 at)
            {
                var m = ModelFactory.Spawn("Lamppost", town, at);
                if (!m.Sockets.TryGetValue("Light", out var sock)) return;
                var l = new GameObject("LampLight").AddComponent<Light>();
                l.transform.SetParent(sock, false);
                l.type = LightType.Point; l.range = 10; l.intensity = 1.2f; l.color = LampLight; l.shadows = LightShadows.None;
                world.torches.Add(l);
            }
            foreach (float z in new[] { -24f, -18f, -12f }) { Lamp(new Vector3(-3, 0, z)); Lamp(new Vector3(3, 0, z)); }
            foreach (var p in new[] { new Vector3(-25.4f, 0, -4.6f), new Vector3(-8, 0, -4.6f), new Vector3(-25.4f, 0, -13.4f), new Vector3(8.6f, 0, -13.4f), new Vector3(24.6f, 0, -9.6f) }) Lamp(p);
            // Bunting across the High Street and along the square
            void Bunting(Vector3 a, Vector3 b)
            {
                var m = ModelFactory.Spawn("Bunting", town, (a + b) / 2 + Vector3.up * 3.55f);
                var d = b - a;
                m.root.transform.rotation = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up));
                m.root.transform.localScale = new Vector3(d.magnitude / 10f, 1, 1);
                foreach (var r in m.Renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Bunting(new Vector3(-3, 0, -18), new Vector3(3, 0, -18));
            Bunting(new Vector3(-3, 0, -12), new Vector3(3, 0, -12));
            Bunting(new Vector3(-25.4f, 0, -4.6f), new Vector3(-8, 0, -4.6f));
            Bunting(new Vector3(-25.4f, 0, -13.4f), new Vector3(-25.4f, 0, -4.6f));
            // Sitting and greenery: benches face the street, planters mark the keep's door and the square's corners
            Prop(town, "Bench", new Vector3(-3.6f, 0, -15), 90, solid: new Vector3(1.8f, .8f, .6f));
            Prop(town, "Bench", new Vector3(3.6f, 0, -21), -90, solid: new Vector3(1.8f, .8f, .6f));
            Prop(town, "Bench", new Vector3(-16, 0, -13.2f), 0, solid: new Vector3(1.8f, .8f, .6f));
            foreach (var p in new[] { new Vector3(-3.4f, 0, -26), new Vector3(3.4f, 0, -26), new Vector3(-26.8f, 0, -14.6f), new Vector3(6.8f, 0, -14.6f) })
                Prop(town, "Planter", p, p.x < 0 ? 90 : -90, solid: new Vector3(1.4f, .7f, .6f));
            Prop(town, "Well", new Vector3(-6, 0, -11.6f), 20, solid: new Vector3(1.9f, 1, 1.9f));
            Prop(town, "Signpost", new Vector3(2.8f, 0, -4.8f), 0);
            // The fishmonger's corner: nets drying, pots stacked, a barrel and crates behind his cart
            Prop(town, "NetRack", new Vector3(-20, 0, -16.6f), 0);
            Prop(town, "LobsterPot", new Vector3(-23.4f, 0, -14.6f), 30);
            Prop(town, "LobsterPot", new Vector3(-23.2f, 0, -15.6f), -10);
            Prop(town, "LobsterPot", new Vector3(-23.3f, .58f, -15.1f), 75);
            Prop(town, "Barrel", new Vector3(-16.8f, 0, -14.8f), 0, solid: new Vector3(.7f, .9f, .7f));
            Prop(town, "Crate", new Vector3(-17.2f, 0, -16.2f), 15, solid: new Vector3(.8f, .8f, .8f));
            // Stock by the shop and the hotdog stand
            Prop(town, "Crate", new Vector3(-14.2f, 0, -9.6f), -12, solid: new Vector3(.8f, .8f, .8f));
            Prop(town, "Crate", new Vector3(-14.1f, .8f, -9.5f), 30);
            Prop(town, "Barrel", new Vector3(6.3f, 0, -10.2f), 0, solid: new Vector3(.7f, .9f, .7f));
            // The plant's yard: drums and crates against its edge
            foreach (var p in new[] { new Vector3(10.2f, 0, -20), new Vector3(11.1f, 0, -20.2f), new Vector3(23.8f, 0, -20), new Vector3(23.9f, 0, -10.2f) })
                Prop(town, "Barrel", p, p.x * 20, solid: new Vector3(.7f, .9f, .7f));
            Prop(town, "Crate", new Vector3(10.4f, 0, -10.4f), 8, solid: new Vector3(.8f, .8f, .8f));
            // Palms in the town's back gardens
            foreach (var p in new[] { new Vector3(-12.6f, 0, -21.4f), new Vector3(13, 0, -21.6f), new Vector3(-48.4f, 0, -16), new Vector3(48.4f, 0, -15) })
                Solid(Prop(town, "PalmTree", p, p.x * 7), new Vector3(0, 1.5f, 0), new Vector3(.5f, 3, .5f));
        }

        // ------------------------------------------------------------------ the beach
        /// <summary>The sand in groups: palm groves and rock headlands at both ends, the picnic to the west, the lifeguard
        /// to the east, sandcastles where children were, boats pulled up at the tide line, grass along the foot of the
        /// wall, a pier off the east point and a line of buoys out at sea. The middle stays open for the fighting (and for
        /// the main menu's volleyball game, at x = -6).</summary>
        static Transform Beach(Transform t)
        {
            var deco = new GameObject("Beach").transform;
            deco.SetParent(t, false);
            GameObject Place(string m, float x, float z, float yaw, Vector3? solid = null, float scale = 1, float y = float.NaN)
            {
                var mi = ModelFactory.Spawn(m, deco, new Vector3(x, float.IsNaN(y) ? Arena.GroundY(z) : y, z), scale);
                mi.root.transform.rotation = Quaternion.Euler(0, yaw, 0);
                if (solid.HasValue) Solid(mi.root, new Vector3(0, solid.Value.y / 2, 0), solid.Value);
                return mi.root;
            }
            var trunk = new Vector3(.5f, 3, .5f);
            // West point: a palm grove and a rock headland running into the sea
            foreach (var (x, z, yaw) in new[] { (-40f, 6f, 0f), (-44.5f, 11f, 60f), (-37.5f, 14.5f, 140f), (-46f, 19f, 250f), (-41.5f, 22f, 300f) }) Place("PalmTree", x, z, yaw, trunk);
            foreach (var (x, z, s) in new[] { (-47f, 27f, 1.3f), (-44.5f, 31f, 1f), (-48.5f, 34f, 1.6f), (-46f, 38f, 1.2f), (-49f, 42f, 1.8f) }) Place("Rock", x, z, x * z, new Vector3(1.4f * s, .8f * s, 1.1f * s), s);
            // East point: the same, and the lifeguard watching the water
            foreach (var (x, z, yaw) in new[] { (40f, 7f, 30f), (45f, 12.5f, 200f), (38.5f, 15.5f, 90f), (46.5f, 18.5f, 320f) }) Place("PalmTree", x, z, yaw, trunk);
            foreach (var (x, z, s) in new[] { (47.5f, 26f, 1.4f), (45f, 30.5f, 1f), (48.5f, 34f, 1.7f), (46.5f, 38.5f, 1.1f), (49f, 42.5f, 1.9f) }) Place("Rock", x, z, x * z, new Vector3(1.4f * s, .8f * s, 1.1f * s), s);
            Place("LifeguardTower", 33, 22, 0, new Vector3(2, 2.3f, 2));
            Place("RopeFence", 29, 25, 90); Place("RopeFence", 29, 29, 90);
            Place("Surfboard", 35.4f, 20.6f, 70);
            // The picnic: umbrellas, towels and sandcastles in the west
            Place("BeachUmbrella", -31, 17, 0); Place("Towel", -29.4f, 17.8f, 15); Place("Towel", -32.6f, 18.4f, -10);
            Place("BeachUmbrella", -24.5f, 21.5f, 0); Place("Towel", -23, 22.6f, 40);
            Place("BeachUmbrella", -34.5f, 24, 0); Place("Towel", -33, 25.5f, 80);
            var castle = new Vector3(1.6f, 1.2f, 1.6f);
            Place("Sandcastle", -27, 13.6f, 15, castle); Place("Sandcastle", -36.6f, 21, -20, castle); Place("Sandcastle", 26, 15, 40, castle);
            // Boats pulled up at the tide line, bows to the sea
            Place("Rowboat", 21, 34.5f, 172, new Vector3(1.2f, .7f, 3)); Place("Rowboat", 25, 35.5f, 186, new Vector3(1.2f, .7f, 3));
            Place("Rowboat", -17, 35, 200, new Vector3(1.2f, .7f, 3));
            Place("Crate", 23, 32.6f, 10, new Vector3(.8f, .8f, .8f));
            // Grass along the foot of the wall (clear of the gates)
            var rng = new System.Random(31);
            for (int i = 0; i < 44; i++)
            {
                float x = (float)(rng.NextDouble() * 88 - 44), z = 1.3f + (float)rng.NextDouble() * 3.2f;
                if (System.Array.Exists(Arena.GapCentres, g => Mathf.Abs(x - g) < 4)) continue;
                var g = Place("DuneGrass", x, z, (float)rng.NextDouble() * 360, null, .8f + (float)rng.NextDouble() * .7f);
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // A pier off the east point, past the bounds, with a buoy at its end; buoys mark the channel out at sea
            for (int i = 0; i < 9; i++) Place("Pier", 58, 32 + i * 4, 0, y: 0);
            Place("Buoy", 60.5f, 69, 0, y: -.2f);
            foreach (float x in new[] { -40f, -15f, 10f, 35f }) Place("Buoy", x, 76, x, y: -.2f);
            return deco;
        }

        /// <summary>Flat rectangles (in XZ) as one mesh at height y: paving, planks, stripes. No collider: the ground has it.</summary>
        static void Quads(Transform parent, string name, IList<Rect> rects, Color c, float y)
        {
            var v = new List<Vector3>(); var tris = new List<int>();
            foreach (var r in rects)
            {
                int k = v.Count;
                v.Add(new Vector3(r.xMin, y, r.yMin)); v.Add(new Vector3(r.xMax, y, r.yMin)); v.Add(new Vector3(r.xMin, y, r.yMax)); v.Add(new Vector3(r.xMax, y, r.yMax));
                tris.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            var mesh = new Mesh { name = name, vertices = v.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Lit(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A flat-shaded ground strip from z0 to z1 that follows Arena.GroundY (sea floor slopes).</summary>
        static void Strip(Transform parent, string name, float x0, float x1, float z0, float z1, Color c, float step = 4f, float smooth = -1)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step));
            var v = new Vector3[(n + 1) * 2]; var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)n), y = Arena.GroundY(z) - .01f;
                v[i * 2] = new Vector3(x0, y, z); v[i * 2 + 1] = new Vector3(x1, y, z);
                if (i < n)
                {
                    int k = i * 6, a = i * 2;
                    tris[k] = a; tris[k + 1] = a + 2; tris[k + 2] = a + 1; tris[k + 3] = a + 1; tris[k + 4] = a + 2; tris[k + 5] = a + 3;
                }
            }
            var mesh = new Mesh { name = name, vertices = v, triangles = tris };
            mesh.RecalculateNormals();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = Mats.Lit(c);
            if (smooth >= 0) { mat = new Material(mat) { name = name }; if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth); }
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        public static GameObject Prop(Transform parent, string model, Vector3 pos, float yaw, Vector3? solid = null)
        {
            var mi = ModelFactory.Spawn(model, parent, pos);
            mi.root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (solid.HasValue) Solid(mi.root, new Vector3(0, solid.Value.y / 2, 0), solid.Value);
            return mi.root;
        }

        static BoxCollider Solid(GameObject go, Vector3 centre, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.center = centre; bc.size = size;
            return bc;
        }
    }
}
