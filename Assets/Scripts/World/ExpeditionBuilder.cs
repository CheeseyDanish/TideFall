// TideWall 3D — builds a Part II stage (an Expedition) in code: the drained lane of seabed, the two standing walls of
// sea along its sides, the objectives, the cache, the hidden Spiral Shard, the gate on, and each stage's set dressing.
// The set dressing carries the hidden story (docs/STORY.md → "How the symbols tell it, stage by stage"): murals are
// slabs with glyphs cut into them, read left to right, and never explained.
//
// Every stage is one lane read from the shore end: the middle stays open for the fight, the seabed's growth gathers in
// clumps against the standing sea on both sides, and five pairs of cairns the expedition stacked mark the way down to
// the gate. Each stage then has its own landmarks: the Ebb a whale's ribs among the town's beached boats, the Kelp
// Cathedral a colonnade between its arches, the Hull Graveyard anchors, drums and a sunken pier among the wrecks, the
// Drowned Keep the town's own street lamps and houses on the sea floor before it, the Heart five columns round the altar.
//
// The editor bakes each stage into its own scene (ExpeditionBaker: TideWall → Rebuild Stages); tests build them here.
using System.Collections.Generic;
using UnityEngine;

namespace TideWall
{
    public static class ExpeditionBuilder
    {
        static readonly Color Seabed = new(.55f, .5f, .4f), Silt = new(.42f, .4f, .36f), Sea = new(.12f, .38f, .52f, .62f),
                              Carved = new(.9f, .86f, .74f, .8f), SeaGlow = new(.5f, 1f, .8f, .22f);

        /// <summary>Lengths of the five stages' lanes (metres from the shore end to the far end).</summary>
        static readonly float[] Lengths = { 170, 160, 170, 160, 120 };

        public static Expedition Build(Transform parent, int stage)
        {
            var root = new GameObject($"Expedition {stage + 1}");
            if (parent != null) root.transform.SetParent(parent, false);
            var ex = root.AddComponent<Expedition>();
            var t = root.transform;
            ex.stageIndex = stage;
            ex.halfWidth = 24;
            ex.length = Lengths[Mathf.Clamp(stage, 0, Lengths.Length - 1)];
            float hw = ex.halfWidth, len = ex.length;
            var rng = new System.Random(4100 + stage);

            // --- the moon (the stages are one night)
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(t, false);
            ex.sun = sunGo.AddComponent<Light>();
            ex.sun.type = LightType.Directional;
            ex.sun.shadows = LightShadows.Soft;
            ex.sun.shadowStrength = .7f;

            // --- the floor: wet sand down the middle, darker silt toward the water
            Ground(t, "Seabed", -hw + 6, hw - 6, -12, len + 12, Seabed, .35f);
            Ground(t, "SiltL", -hw - 4, -hw + 6, -12, len + 12, Silt, .55f);
            Ground(t, "SiltR", hw - 6, hw + 4, -12, len + 12, Silt, .55f);

            // --- the sea, standing on both sides as a wall (and behind the far end), with the Spiral in it
            var sea = new GameObject("Standing sea").transform;
            sea.SetParent(t, false);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(sea, $"Sea wall {(side < 0 ? "L" : "R")}", new Vector3(side * (hw + 1.5f), 7, len / 2), new Vector3(3, 14, len + 30), Mats.Transparent(Sea), solid: true);
                Box(sea, "Foam", new Vector3(side * (hw - .1f), .08f, len / 2), new Vector3(.6f, .16f, len + 30), Mats.Lit(new Color(.88f, .94f, .96f)), solid: false);
                for (float z = 18; z < len; z += 34)
                    Glyphs.Decal(sea, "spiral", new Vector3(side * (hw - .05f), 6.5f + (float)rng.NextDouble() * 3, z), Quaternion.Euler(0, side * 90, 0), 5, SeaGlow, glow: true);
            }
            Box(sea, "Sea wall far", new Vector3(0, 7, len + 14), new Vector3(hw * 2 + 6, 14, 3), Mats.Transparent(Sea), solid: true);
            Box(sea, "Behind", new Vector3(0, 2, -11), new Vector3(hw * 2, 4, 1), null, solid: true);   // the way home is closed for tonight

            // --- where creatures step out of the walls: every 12 m down both sides
            var spawns = new GameObject("Creature spawns").transform;
            spawns.SetParent(t, false);
            for (float z = 14; z < len - 4; z += 12)
                foreach (float side in new[] { -1f, 1f })
                {
                    var s = new GameObject($"Spawn {(side < 0 ? "L" : "R")} {z}").transform;
                    s.SetParent(spawns, false);
                    s.localPosition = new Vector3(side * (hw - 1.5f), 0, z);
                    ex.creatureSpawns.Add(s);
                }

            // --- the start: the expedition walks in from the shore end; the cache it sent ahead
            var start = new GameObject("Player start").transform;
            start.SetParent(t, false);
            start.localPosition = new Vector3(0, 0, 4);
            ex.playerStart = start;
            SupplyCache.Create(t, new Vector3(-7, 0, 9), 160);
            // The casino came too: the crab's card crate, on the other side of the start
            var crate = ModelFactory.Spawn("CasinoCrate", t, new Vector3(7, 0, 9)).root;
            crate.transform.rotation = Quaternion.Euler(0, 200, 0);
            var cc = crate.AddComponent<BoxCollider>(); cc.center = new Vector3(0, .5f, 0); cc.size = new Vector3(1.8f, 1, 1.2f);
            Interactable.Add<CasinoBooth>(crate, "CASINO", 3f);

            // --- the seabed's growth, in clumps against the walls of water (clear of the creature spawns' way in and the shard)
            var dress = new GameObject("Seabed dressing").transform;
            dress.SetParent(t, false);
            for (float z = 14; z < len - 8; z += 13)
                foreach (float side in new[] { -1f, 1f })
                    Clump(dress, new Vector3(side * (14.5f + (float)rng.NextDouble() * 3.5f), 0, z + (float)rng.NextDouble() * 5), rng, ShardNear(stage, side, z));
            // --- the expedition's cairns: five pairs marking the way down the lane
            for (int i = 0; i < 5; i++)
            {
                float z = 14 + i * (len - 34) / 4f;
                foreach (float side in new[] { -1f, 1f })
                {
                    var c = ModelFactory.Spawn("Cairn", dress, new Vector3(side * 7.5f, 0, z), 1, colliders: true, triggers: false);
                    c.root.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0);
                }
            }

            // --- the stage itself
            switch (stage)
            {
                case 0: Ebb(ex, t, rng); break;
                case 1: KelpCathedral(ex, t, rng); break;
                case 2: HullGraveyard(ex, t, rng); break;
                case 3: DrownedKeep(ex, t, rng); break;
                default: Heart(ex, t); break;
            }

            if (stage < 4) ex.exit = ExitGate.Create(t, new Vector3(0, 0, len - 5));
            return ex;
        }

        // ------------------------------------------------------------------ the five stages
        /// <summary>The Ebb: brood spires down the lane; Saltmarrow's own boats beached on the way, crest on every one.</summary>
        static void Ebb(Expedition ex, Transform t, System.Random rng)
        {
            float[] z = { 38, 72, 104, 138 };
            for (int i = 0; i < z.Length; i++)
                ex.objectives.Add(BroodSpire.Create(t, new Vector3(i % 2 == 0 ? -8 : 9, 0, z[i]), i % 2 == 0 ? 20 : -25));
            // Beached boats: the town's, left by the last tide that went out this far
            foreach (var (pos, yaw) in new[] { (new Vector3(14, 0, 22), 70f), (new Vector3(-17, 0, 55), -40f), (new Vector3(16, 0, 90), 120f), (new Vector3(-15, 0, 120), 10f) })
                Boat(t, pos, yaw);
            ShardStone.Create(t, new Vector3(-20.5f, 0, 58), 0);   // tucked behind the second boat, against the water
            // A whale's ribs half way down, and what the boats were carrying spilled beside them
            Piece(t, "Ribs", new Vector3(13, 0, 64), 25, 1.2f, true);
            Piece(t, "LobsterPot", new Vector3(12, 0, 24.5f), 40); Piece(t, "LobsterPot", new Vector3(-14.4f, 0, 57.8f), -20);
            Piece(t, "Barrel", new Vector3(13.6f, 0, 92.6f), 0, 1, true); Piece(t, "Crate", new Vector3(-13.2f, 0, 122.4f), 30, 1, true);
        }

        /// <summary>The Kelp Cathedral: arches older than the town, murals of the pact, beacons that are the sea's own lamps.</summary>
        static void KelpCathedral(Expedition ex, Transform t, System.Random rng)
        {
            for (float z = 20; z < ex.length - 14; z += 16)
            {
                var arch = ModelFactory.Spawn("Arch", t, new Vector3(0, 0, z), 2.6f, colliders: true, triggers: false);
                arch.root.name = "Arch";
            }
            float[] bz = { 42, 88, 128 };
            for (int i = 0; i < bz.Length; i++)
                ex.objectives.Add(Beacon.Create(t, new Vector3(i == 1 ? 10 : -10, 0, bz[i]), 0));
            // The pact, in four panels: the sea and the five; two hands; the heart passing from the sea to them; a calm wave
            Mural(t, new Vector3(-17, 0, 30), Vector3.right, "spiral", "figure", "petals");
            Mural(t, new Vector3(17, 0, 60), Vector3.left, "hand", "hand");
            Mural(t, new Vector3(-17, 0, 100), Vector3.right, "wave", "heart", "figure");
            Mural(t, new Vector3(17, 0, 140), Vector3.left, "wave", "spiral");
            ShardStone.Create(t, new Vector3(20.5f, 0, 112), 1);   // beside the third arch's far pillar, in the kelp
            // A colonnade between the arches, coral at the columns' feet
            for (float z = 28; z < ex.length - 14; z += 16)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (Mathf.Abs(side * 12.5f - 20.5f) < 4 && Mathf.Abs(z - 112) < 6) continue;
                    Piece(t, "SeaPillar", new Vector3(side * 12.5f, 0, z), side * 90 + z, 1.3f, true);
                    Piece(t, "CoralFan", new Vector3(side * 11.2f, 0, z + 1.6f), side * 90, 1.2f);
                }
        }

        /// <summary>The Hull Graveyard: a wall of Saltmarrow wrecks across the lane, and one wreck for every run you've played.</summary>
        static void HullGraveyard(Expedition ex, Transform t, System.Random rng)
        {
            ex.objectives.Add(WreckBarrier.Create(t, new Vector3(0, 0, 128), ex.halfWidth, new Vector3(7, 0, 112)));
            ex.memorialField = new Bounds(new Vector3(0, 0, 70), new Vector3(36, 1, 80));
            // The old wrecks, always here (the memorials of your own runs are laid among them when the stage starts)
            for (int i = 0; i < 6; i++)
                Boat(t, new Vector3((i % 2 == 0 ? -1 : 1) * (12 + (float)rng.NextDouble() * 6), 0, 24 + i * 16), (float)rng.NextDouble() * 360, wrecked: true);
            ShardStone.Create(t, new Vector3(-21, 0, 116), 2);   // in the corner before the wreck-wall
            // Anchors and drums among the wrecks, and a pier that went down with them
            foreach (var (pos, yaw) in new[] { (new Vector3(-9, 0, 34), 30f), (new Vector3(10, 0, 58), -60f), (new Vector3(-11, 0, 86), 110f) })
                Piece(t, "Anchor", pos + Vector3.up * .2f, yaw, 2.2f).transform.localRotation = Quaternion.Euler(70, yaw, 10);
            foreach (var p in new[] { new Vector3(15, 0, 40), new Vector3(-14, 0, 72), new Vector3(16.5f, 0, 100) }) Piece(t, "Barrel", p, p.z * 7, 1, true);
            for (int i = 0; i < 3; i++)
                Piece(t, "Pier", new Vector3(17.5f, -1.1f - i * .4f, 60 + i * 4), 0).transform.localRotation = Quaternion.Euler(4 + i * 3, 0, -8 - i * 4);
        }

        /// <summary>The Drowned Keep: the town's keep, stone for stone, on the sea floor. The Eye over its door; the
        /// theft on the slabs before it. Hold the ring before its window.</summary>
        static void DrownedKeep(Expedition ex, Transform t, System.Random rng)
        {
            float kz = 118;
            var keep = ModelFactory.Spawn("Keep", t, new Vector3(0, 0, kz), 1, colliders: true, triggers: false);
            keep.root.transform.localRotation = Quaternion.Euler(0, 180, 0);   // its window faces the shore
            var b = ModelFactory.Bounds(keep.root);
            Glyphs.DecalOn(t, "eye", new Vector3(0, b.min.y + b.size.y * .62f, b.min.z - .06f), Vector3.back, 2.2f, new Color(.6f, 1f, .85f, .85f), glow: true);
            Glyphs.DecalOn(t, "crest", new Vector3(0, b.min.y + b.size.y * .82f, b.min.z - .06f), Vector3.back, 1.6f, Carved);
            // The first wall: broken sections in front of it
            for (int i = 0; i < 7; i++)
            {
                float x = -18 + i * 6;
                if (Mathf.Abs(x) < 5) continue;
                string m = i % 2 == 0 ? "WallSegment" : "WallRubble";
                var w = ModelFactory.Spawn(m, t, new Vector3(x, 0, kz - 34), 1, colliders: true, triggers: false);
                w.root.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 16 - 8, (i % 2 == 0 ? 1 : 0) * ((float)rng.NextDouble() * 10 - 5));
            }
            ex.objectives.Add(HoldRing.Create(t, new Vector3(0, 0, kz - 20), 11, 120));   // (the stage's holdSeconds when it starts)
            // The theft: the five carry the heart away; a keep; the wave rises; a wall
            Mural(t, new Vector3(-17, 0, 46), Vector3.right, "figure", "heart", "hand");
            Mural(t, new Vector3(17, 0, 64), Vector3.left, "keep", "heart");
            Mural(t, new Vector3(-17, 0, 82), Vector3.right, "wave", "keep");
            Mural(t, new Vector3(17, 0, 100), Vector3.left, "crest", "tally");
            ShardStone.Create(t, new Vector3(0, 0, kz + 14), 3);   // round the back of the keep
            // The town's own street on the sea floor before it: lamps leaning along the way in, houses sunk to the eaves
            for (int i = 0; i < 5; i++)
                foreach (float side in new[] { -1f, 1f })
                    Piece(t, "Lamppost", new Vector3(side * 4.5f, 0, 18 + i * 12), 0).transform.localRotation = Quaternion.Euler(side * (6 + i * 3), 0, (i % 2 == 0 ? 1 : -1) * 7);
            foreach (var (m, x, z, tilt) in new[] { ("HouseA", -17.5f, 40f, 9f), ("HouseD", 17.5f, 52f, -12f), ("HouseC", -17f, 76f, -6f), ("HouseB", 17f, 88f, 10f) })
            {
                var h = Piece(t, m, new Vector3(x, -1.6f, z), x < 0 ? 90 : -90, 1, true);
                h.transform.localRotation = Quaternion.Euler(tilt, x < 0 ? 90 : -90, tilt * .6f);
            }
        }

        /// <summary>The Heart: the trench's end. The Tidemother, the Heart she grew, and the hollow beside it.</summary>
        static void Heart(Expedition ex, Transform t)
        {
            float az = ex.length - 30;
            ex.objectives.Add(HeartAltar.Create(t, new Vector3(0, 0, az), new Vector3(0, 0, az - 12)));
            Mural(t, new Vector3(-17, 0, 30), Vector3.right, "mark", "crest", "spiral");
            ShardStone.Create(t, new Vector3(19, 0, az + 6), 4);   // behind the hollow's side
            // Five columns stand round the altar, the way in left open; a whale's ribs on the way down
            for (int i = 0; i < 5; i++)
            {
                float a = (-54 + i * 72) * Mathf.Deg2Rad;
                Piece(t, "SeaPillar", new Vector3(Mathf.Sin(a) * 15, 0, az + Mathf.Cos(a) * 15), i * 72, 1.5f, true);
            }
            Piece(t, "Ribs", new Vector3(-13, 0, 50), -20, 1.3f, true);
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A Saltmarrow boat: a hull with a mast and the crest on its sail (or a wreck: on its side, crest and tally).</summary>
        static void Boat(Transform t, Vector3 pos, float yaw, bool wrecked = false)
        {
            var hull = ModelFactory.Spawn("WreckHull", t, pos, 1.1f, colliders: true, triggers: false);
            hull.root.transform.localRotation = Quaternion.Euler(0, yaw, wrecked ? 55 : 14);
            Glyphs.Decal(hull.root.transform, "crest", new Vector3(.62f, 1.1f, 0), Quaternion.Euler(0, -90, 0), 1.2f, Carved);
            if (wrecked) { Glyphs.Decal(hull.root.transform, "tally", new Vector3(.62f, .5f, 1.2f), Quaternion.Euler(0, -90, 0), .7f, Carved); return; }
            // The sail: a pale cloth on a mast, the crest on it
            var sail = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sail.name = "Sail";
            Object.DestroyImmediate(sail.GetComponent<Collider>());
            sail.transform.SetParent(hull.root.transform, false);
            sail.transform.localPosition = new Vector3(0, 3.2f, .3f);
            sail.transform.localRotation = Quaternion.Euler(0, 90, 0);
            sail.transform.localScale = new Vector3(2.2f, 2.4f, 1);
            sail.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(.86f, .8f, .68f));
            Glyphs.Decal(sail.transform, "crest", new Vector3(0, 0, -.01f), Quaternion.identity, .7f, new Color(.55f, .12f, .1f, .9f));
            Glyphs.Decal(sail.transform, "crest", new Vector3(0, 0, .01f), Quaternion.Euler(0, 180, 0), .7f, new Color(.55f, .12f, .1f, .9f));
        }

        /// <summary>One piece of set dressing (solid if asked).</summary>
        static GameObject Piece(Transform t, string model, Vector3 pos, float yaw, float scale = 1, bool solid = false)
        {
            var m = ModelFactory.Spawn(model, t, pos, scale, colliders: solid, triggers: false);
            m.root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return m.root;
        }

        /// <summary>A clump of the seabed's growth: a rock or a fallen column, kelp, and a coral fan or two. Its rock and
        /// column are solid; the soft things aren't. Near a shard stone it stays soft and low, so the shard can be found.</summary>
        static void Clump(Transform t, Vector3 at, System.Random rng, bool soft)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            if (!soft) Piece(t, rng.NextDouble() < .25 ? "SeaPillar" : "Rock", at, R(0, 360), rng.NextDouble() < .25 ? .9f : R(1.1f, 2.2f), true);
            int kelp = soft ? 1 : 2 + rng.Next(3);
            for (int k = 0; k < kelp; k++)
                Piece(t, "Kelp", at + new Vector3(R(-2.5f, 2.5f), 0, R(-2.5f, 2.5f)), R(0, 360), R(1.6f, 3.6f));
            if (rng.NextDouble() < .7) Piece(t, "CoralFan", at + new Vector3(R(-2, 2), 0, R(-2, 2)), R(0, 360), R(.8f, 1.5f));
            if (rng.NextDouble() < .4) Piece(t, "Shell", at + new Vector3(R(-1.5f, 1.5f), 0, R(-1.5f, 1.5f)), R(0, 360), 2.4f);
        }

        /// <summary>Is this stage's shard stone on this side near this point? (Its clump stays soft and low.)</summary>
        static bool ShardNear(int stage, float side, float z)
        {
            var (sx, sz) = stage switch { 0 => (-20.5f, 58f), 1 => (20.5f, 112f), 2 => (-21f, 116f), 3 => (0f, 132f), _ => (19f, 96f) };
            return Mathf.Sign(sx) == side && Mathf.Abs(z - sz) < 9;
        }

        /// <summary>A carved slab beside the lane, its face toward `facing`, with glyphs cut into it left to right.</summary>
        public static GameObject Mural(Transform t, Vector3 pos, Vector3 facing, params string[] glyphs)
        {
            var slab = ModelFactory.Spawn("MuralSlab", t, pos, 1, colliders: true, triggers: false).root;
            slab.name = "Mural " + string.Join(" ", glyphs);
            slab.transform.localRotation = Quaternion.LookRotation(-facing);   // the slab's -Z face looks along `facing`
            float step = 2.6f / glyphs.Length;
            for (int i = 0; i < glyphs.Length; i++)
                Glyphs.Decal(slab.transform, glyphs[i], new Vector3(-1.3f + step * (i + .5f), 1.6f, -.27f), Quaternion.identity, Mathf.Min(1.4f, step * .9f), Carved);
            return slab;
        }

        static void Ground(Transform parent, string name, float x0, float x1, float z0, float z1, Color c, float smooth)
        {
            var mesh = new Mesh
            {
                name = name,
                vertices = new[] { new Vector3(x0, -.01f, z0), new Vector3(x1, -.01f, z0), new Vector3(x0, -.01f, z1), new Vector3(x1, -.01f, z1) },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Mats.Lit(c)) { name = name };
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static GameObject Box(Transform parent, string name, Vector3 centre, Vector3 size, Material mat, bool solid)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localScale = size;
            if (mat != null)
            {
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else Object.DestroyImmediate(go.GetComponent<Renderer>());
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
