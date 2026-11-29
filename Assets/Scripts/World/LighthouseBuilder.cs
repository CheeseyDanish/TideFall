// TideWall 3D — builds The Last Light's level in code: a hill of sand in the open sea (its height is Arena.IslandY, so what
// you see is what the rules use), the lighthouse on top with its lamp, the fishmonger, supplies and a hotdog stand. The
// editor bakes it into its own scene (LighthouseBaker: TideWall → Rebuild The Last Light).
//
// The island is laid out around the tower: a paved keeper's yard ringed by five torches holds the camp (supplies, the
// try-pot with its nets and pots, the hotdog stand and a bench); one torch-lit path winds down the south-west slope to a
// jetty; three palm groves and three rock outcrops break up the slope, so as the tide climbs you can see how far it has
// come by what it has swallowed.
using System.Collections.Generic;
using UnityEngine;

namespace TideWall
{
    public static class LighthouseBuilder
    {
        public static Lighthouse Build(Transform parent)
        {
            var root = new GameObject("The Last Light");
            if (parent != null) root.transform.SetParent(parent, false);
            var level = root.AddComponent<Lighthouse>();
            var t = root.transform;

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(t, false);
            level.sun = sunGo.AddComponent<Light>();
            level.sun.type = LightType.Directional;
            level.sun.shadows = LightShadows.Soft;
            level.sun.shadowStrength = .75f;

            Ground(t);
            var sea = Water.Build(t, new Rect(-130, -130, 260, 260), 3.5f);
            sea.DropFoam();
            // Past the waves, flat water out to the horizon (it moves with the sea as the tide does)
            var far = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Util.Destroy(far.GetComponent<Collider>());
            far.name = "Far Sea";
            far.transform.SetParent(sea.transform, false);
            far.transform.localPosition = Vector3.down * .3f;
            far.transform.localRotation = Quaternion.Euler(90, 0, 0);
            far.transform.localScale = Vector3.one * 1800;
            far.GetComponent<MeshRenderer>().sharedMaterial = Mats.Lit(new Color(.25f, .57f, .79f));
            far.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float top = Arena.IslandTop;
            var towerAt = new GameObject("Lighthouse").transform;
            towerAt.SetParent(t, false);
            towerAt.position = new Vector3(0, top, 0);
            LighthouseTower.Build(towerAt);
            float roomY = top + LighthouseTower.LampHeight;
            level.lampHeight = LighthouseTower.LampHeight;

            var lampGo = new GameObject("Lamp");
            lampGo.transform.SetParent(t, false);
            lampGo.transform.position = new Vector3(0, roomY, 0);
            level.lamp = lampGo.transform;
            var beam = ModelFactory.Spawn("LampBeam", level.lamp, Vector3.zero);
            foreach (var r in beam.Renderers) { r.sharedMaterial = Mats.ParticleAdditive; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            level.beam = beam.root.transform;
            var lightGo = new GameObject("Beam Light");
            lightGo.transform.SetParent(level.lamp, false);
            level.beamLight = lightGo.AddComponent<Light>();
            level.beamLight.type = LightType.Spot;
            level.beamLight.range = 70; level.beamLight.intensity = 60; level.beamLight.color = new Color(1, .9f, .65f);
            level.beamLight.shadows = LightShadows.None;

            // The lamp itself glows, and beside it you can take it over or set off the flare
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Util.Destroy(glow.GetComponent<Collider>());
            glow.name = "Lamp Glow";
            glow.transform.SetParent(level.lamp, false);
            glow.transform.localScale = Vector3.one * 2.6f;
            glow.GetComponent<MeshRenderer>().sharedMaterial = Mats.ParticleAdditive;
            glow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            level.lampGlow = glow.transform;
            var flareGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Util.Destroy(flareGlow.GetComponent<Collider>());
            flareGlow.name = "Flare Glow";
            flareGlow.transform.SetParent(level.lamp, false);
            flareGlow.GetComponent<MeshRenderer>().sharedMaterial = Mats.ParticleAdditive;
            flareGlow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flareGlow.SetActive(false);
            level.flareGlow = flareGlow.transform;
            var flareSun = new GameObject("Flare Light");
            flareSun.transform.SetParent(t, false);
            flareSun.transform.rotation = Quaternion.Euler(80, 0, 0);
            level.flareLight = flareSun.AddComponent<Light>();
            level.flareLight.type = LightType.Directional; level.flareLight.color = new Color(1, .96f, .86f); level.flareLight.shadows = LightShadows.None;
            level.flareLight.enabled = false;
            float deck = top + LighthouseTower.DeckHeight;
            Interactable.Add<LampDoor>(Marker(t, "Lamp Handle", new Vector3(0, deck, -1.6f)), "LAMP", 2.2f);
            var lever = Marker(t, "Flare Lever", new Vector3(2.4f, deck, 0));
            LeverPart(lever.transform, new Vector3(0, .5f, 0), new Vector3(.5f, 1, .3f), Vector3.zero, new Color(.3f, .3f, .33f));
            LeverPart(lever.transform, new Vector3(0, 1.3f, 0), new Vector3(.09f, .9f, .09f), new Vector3(0, 0, -20), new Color(.72f, .56f, .24f));
            LeverPart(lever.transform, new Vector3(.16f, 1.72f, 0), new Vector3(.2f, .2f, .2f), Vector3.zero, new Color(.85f, .15f, .12f));
            Interactable.Add<LampFlare>(lever, "FLARE", 2.2f);

            // The ground floor: the shop, and the calendar on the wall
            Interactable.Add<ShopKiosk>(WorldBuilder.Prop(t, "ShopKiosk", new Vector3(0, top + .05f, 2.8f), 180, solid: new Vector3(2.4f, 2, 1)), "SHOP", 3.2f);
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Util.Destroy(board.GetComponent<Collider>());
            board.name = "Calendar";
            board.transform.SetParent(t, false);
            board.transform.position = new Vector3(5.45f, top + 1.9f, 0);
            board.transform.rotation = Quaternion.LookRotation(Vector3.right);
            board.transform.localScale = new Vector3(2.5f, 2.3f, .06f);
            board.GetComponent<MeshRenderer>().sharedMaterial = Mats.Lit(new Color(.92f, .87f, .72f));
            var page = new GameObject("Page").transform;
            page.SetParent(t, false);
            page.position = board.transform.position + Vector3.left * .05f;
            page.rotation = board.transform.rotation;
            level.calendar = page;
            Reef(t, level, sea.transform);

            var camp = new GameObject("Camp").transform;
            camp.SetParent(t, false);
            camp.position = new Vector3(0, top, 0);
            SupplyCache.Create(camp, new Vector3(8.8f, 0, 3), 250);
            Interactable.Add<Fishmonger>(WorldBuilder.Prop(camp, "FishmongerCart", new Vector3(-8.8f, 0, 3), 110, solid: new Vector3(2.2f, 2, 1)), "TRY-POT", 2.8f);
            Interactable.Add<HotdogStand>(WorldBuilder.Prop(camp, "HotdogStand", new Vector3(1, 0, 9.6f), 180, solid: new Vector3(2, 2, 1.2f)), "HOTDOGS", 3.6f);

            // The camp's own clutter, grouped by what it belongs to
            WorldBuilder.Prop(camp, "Barrel", new Vector3(10.5f, 0, 1.4f), 0, solid: new Vector3(.7f, .9f, .7f));
            WorldBuilder.Prop(camp, "Crate", new Vector3(10.3f, 0, 4.9f), 25, solid: new Vector3(.8f, .8f, .8f));
            WorldBuilder.Prop(camp, "Crate", new Vector3(10.3f, .8f, 4.9f), 60);
            WorldBuilder.Prop(camp, "NetRack", new Vector3(-10.7f, 0, 5.6f), 110);
            WorldBuilder.Prop(camp, "LobsterPot", new Vector3(-10.4f, 0, .6f), 20);
            WorldBuilder.Prop(camp, "LobsterPot", new Vector3(-10.1f, 0, -.5f), 80);
            WorldBuilder.Prop(camp, "Bench", new Vector3(-2.6f, 0, 10.2f), 170, solid: new Vector3(1.8f, .8f, .6f));
            Hillside(t, level);
            return level;
        }

        // ------------------------------------------------------------------ the hillside
        const float PathAngle = 225, JettyFrom = 36, JettyLength = 20;

        /// <summary>Where the path down to the jetty runs at a given distance from the tower: south-west, winding a little.</summary>
        static Vector3 PathAt(float r, float side = 0)
        {
            float a = (PathAngle + 9 * Mathf.Sin(r / 5f) * Mathf.Clamp01((JettyFrom - r) / 8)) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var at = dir * r + new Vector3(-dir.z, 0, dir.x) * side;
            at.y = Arena.IslandY(at.x, at.z);
            return at;
        }

        static void Hillside(Transform t, Lighthouse level)
        {
            var hill = new GameObject("Hillside").transform;
            hill.SetParent(t, false);
            float top = Arena.IslandTop;
            Light Torch(Vector3 at)
            {
                var m = ModelFactory.Spawn("Torch", hill, at);
                if (!m.Sockets.TryGetValue("Flame", out var flame)) return null;
                var l = new GameObject("Torch Light").AddComponent<Light>();
                l.transform.SetParent(flame, false);
                l.type = LightType.Point; l.range = 8; l.color = new Color(1, .65f, .3f); l.shadows = LightShadows.None;
                level.torches.Add(l);
                return l;
            }
            GameObject Put(string model, Vector3 at, float yaw, float scale = 1, float sink = 0, bool solid = false)
            {
                at.y = Arena.IslandY(at.x, at.z) - sink;
                var m = ModelFactory.Spawn(model, hill, at, scale, colliders: solid, triggers: false);
                m.root.transform.rotation = Quaternion.Euler(0, yaw, 0);
                return m.root;
            }
            Vector3 Polar(float deg, float r) => new(Mathf.Cos(deg * Mathf.Deg2Rad) * r, 0, Mathf.Sin(deg * Mathf.Deg2Rad) * r);

            // The keeper's yard: a ring of flagstones round the tower, five torches on its edge
            Ring(hill, "Yard", 6.8f, 11.2f, top + .03f, new Color(.7f, .66f, .58f));
            Ring(hill, "Yard Kerb", 11.2f, 11.6f, top + .04f, new Color(.48f, .45f, .4f));
            for (int i = 0; i < 5; i++) Torch(Polar(PathAngle + 36 + i * 72, 11.9f) + Vector3.up * top);
            // The path: flagstones winding down to the jetty, torches on alternate sides, a signpost where it leaves the yard
            PathStrip(hill, 11.2f, JettyFrom + .5f);
            for (int i = 0; i < 5; i++) Torch(PathAt(14 + i * 5, (i % 2 == 0 ? 1 : -1) * 2.1f));
            Put("Signpost", PathAt(12, 1.8f), PathAngle + 90);
            // The jetty: planks on piles out over the water, a buoy off its end, a boat pulled up beside it
            var dir = (PathAt(JettyFrom + 1) - PathAt(JettyFrom)); dir.y = 0; dir.Normalize();
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var start = PathAt(JettyFrom);
            for (int i = 0; i < 5; i++)
            {
                var at = start + dir * (2 + i * 4);
                at.y = start.y - .25f - 1.2f + .25f;
                var seg = ModelFactory.Spawn("Pier", hill, at);
                seg.root.transform.rotation = Quaternion.Euler(0, yaw, 0);
                var deck = seg.root.AddComponent<BoxCollider>();
                deck.center = new Vector3(0, 1.1f, 0); deck.size = new Vector3(2.6f, .2f, 4);
            }
            var buoy = ModelFactory.Spawn("Buoy", hill, start + dir * (JettyLength + 4) + Vector3.down * (start.y + .2f));
            buoy.root.name = "Buoy";
            Put("Rowboat", PathAt(JettyFrom + 2, -5), yaw + 160, 1, .1f, solid: true);
            // Three palm groves on the slope, grass round their feet
            var rng = new System.Random(5150);
            foreach (var (deg, r) in new[] { (70f, 19f), (140f, 24f), (320f, 17f) })
            {
                for (int k = 0; k < 4; k++)
                {
                    var at = Polar(deg + (k - 1.5f) * 9, r + (k % 2) * 4 - 1);
                    var palm = Put("PalmTree", at, (float)rng.NextDouble() * 360, .8f + (float)rng.NextDouble() * .4f);
                    var c = palm.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.5f, 0); c.size = new Vector3(.5f, 3, .5f);
                }
                for (int k = 0; k < 7; k++) Put("DuneGrass", Polar(deg + (float)(rng.NextDouble() - .5) * 30, r - 3 + (float)rng.NextDouble() * 8), (float)rng.NextDouble() * 360, .9f);
            }
            // Three outcrops of rock at the waterline, the outer stones half drowned
            foreach (float deg in new[] { 20f, 110f, 280f })
                for (int k = 0; k < 5; k++)
                    Put("Rock", Polar(deg + (k - 2) * 4, 38 + k * 2.5f), (float)rng.NextDouble() * 360, 1.2f + k * .35f, k * .2f, solid: true);
            // Grass along the path's edges
            for (int i = 0; i < 12; i++) Put("DuneGrass", PathAt(13 + i * 2, (i % 2 == 0 ? 1 : -1) * (2.6f + (float)rng.NextDouble())), (float)rng.NextDouble() * 360, .8f);
        }

        /// <summary>A flat ring of paving round the tower at height y.</summary>
        static void Ring(Transform t, string name, float r0, float r1, float y, Color c)
        {
            const int Sides = 72;
            var v = new Vector3[Sides * 2]; var tris = new int[Sides * 6];
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2 / Sides;
                v[i * 2] = new Vector3(Mathf.Cos(a) * r0, y, Mathf.Sin(a) * r0);
                v[i * 2 + 1] = new Vector3(Mathf.Cos(a) * r1, y, Mathf.Sin(a) * r1);
                int n = (i + 1) % Sides, k = i * 6;
                tris[k] = i * 2; tris[k + 1] = n * 2; tris[k + 2] = i * 2 + 1; tris[k + 3] = i * 2 + 1; tris[k + 4] = n * 2; tris[k + 5] = n * 2 + 1;
            }
            Flat(t, name, v, tris, c);
        }

        /// <summary>The path as a strip of flagstones that follows the ground, with a darker stone every few steps.</summary>
        static void PathStrip(Transform t, float r0, float r1)
        {
            var v = new List<Vector3>(); var tris = new List<int>(); var dv = new List<Vector3>(); var dt = new List<int>();
            int n = Mathf.CeilToInt((r1 - r0) / .8f);
            for (int i = 0; i < n; i++)
            {
                float a = r0 + i * .8f, b = Mathf.Min(r1, a + .72f);
                var (vs, ts) = i % 4 == 0 ? (dv, dt) : (v, tris);
                int k = vs.Count;
                foreach (var (r, side) in new[] { (a, -1.4f), (a, 1.4f), (b, -1.4f), (b, 1.4f) }) vs.Add(PathAt(r, side) + Vector3.up * .05f);
                ts.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            Flat(t, "Path", v.ToArray(), tris.ToArray(), new Color(.7f, .66f, .58f));
            Flat(t, "Path Dark", dv.ToArray(), dt.ToArray(), new Color(.58f, .55f, .5f));
        }

        static void Flat(Transform t, string name, Vector3[] v, int[] tris, Color c)
        {
            var mesh = new Mesh { name = name, vertices = v, triangles = tris };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // Both windings face up whichever way a strip was wound
            var normals = mesh.normals;
            if (normals.Length > 0 && normals[0].y < 0) { System.Array.Reverse(tris); mesh.triangles = tris; mesh.RecalculateNormals(); }
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Lit(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void LeverPart(Transform t, Vector3 at, Vector3 size, Vector3 turn, Color c)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Util.Destroy(part.GetComponent<Collider>());
            part.name = "Lever Part";
            part.transform.SetParent(t, false);
            part.transform.localPosition = at;
            part.transform.localRotation = Quaternion.Euler(turn);
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = Mats.Lit(c);
        }

        static GameObject Marker(Transform t, string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.transform.position = at;
            return go;
        }

        /// <summary>What the light is for: rocks and the ships they've already had, out past where you can wade. And, in the
        /// dark, something looking back from the water.</summary>
        static void Reef(Transform t, Lighthouse level, Transform sea)
        {
            var rng = new System.Random(8128);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var reef = new GameObject("Reef").transform;
            reef.SetParent(t, false);
            void Place(string model, float rFrom, float rTo, float size, float sink, float tilt)
            {
                float a = R(0, Mathf.PI * 2), d = R(rFrom, rTo);
                var at = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                at.y = Arena.IslandY(at.x, at.z) - sink;
                var m = ModelFactory.Spawn(model, reef, at, size);
                m.root.transform.rotation = Quaternion.Euler(R(-tilt, tilt), R(0, 360), R(-tilt, tilt));
            }
            for (int i = 0; i < 60; i++) Place("Rock", 68, 128, R(5, 16), R(0, 1), 18);
            for (int i = 0; i < 12; i++) Place("WreckHull", 72, 125, R(4.5f, 8), 0, 28);
            for (int i = 0; i < 5; i++) Place("Anchor", 70, 110, R(3, 5), 1, 35);

            var eyes = new GameObject("Eyes");
            eyes.transform.SetParent(sea, false);
            for (int i = 0; i < 26; i++)
            {
                float a = R(0, 360), d = R(48, 64), gap = R(.5f, .9f);
                var at = Quaternion.Euler(0, a, 0) * Vector3.forward * d + Vector3.up * R(.4f, .9f);
                var side = Quaternion.Euler(0, a, 0) * Vector3.right * gap;
                foreach (var o in new[] { at - side, at + side })
                {
                    var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Util.Destroy(eye.GetComponent<Collider>());
                    eye.name = "Eye";
                    eye.transform.SetParent(eyes.transform, false);
                    eye.transform.localPosition = o;
                    eye.transform.localScale = Vector3.one * .28f;
                    eye.GetComponent<MeshRenderer>().sharedMaterial = Mats.ParticleAdditive;
                    eye.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            eyes.SetActive(false);
            level.eyes = eyes;
        }

        /// <summary>The hill as a mesh of rings: pale dry sand on top, darkening toward the seabed.</summary>
        static void Ground(Transform t)
        {
            const int Rings = 70, Sides = 160;
            const float MaxR = 130;
            var v = new Vector3[Rings * Sides + 1];
            var c = new Color[v.Length];
            var tris = new int[(Rings - 1) * Sides * 6 + Sides * 3];
            v[0] = new Vector3(0, Arena.IslandY(0, 0), 0);
            c[0] = Color.white;
            int ti = 0;
            for (int r = 0; r < Rings; r++)
            {
                float rr = Mathf.Pow((r + 1) / (float)Rings, 1.5f) * MaxR;
                for (int s = 0; s < Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2;
                    float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr;
                    float y = Arena.IslandY(x, z);
                    v[1 + r * Sides + s] = new Vector3(x, y, z);
                    float wet = Mathf.InverseLerp(Arena.IslandTop * .6f, -1.5f, y);
                    c[1 + r * Sides + s] = Color.Lerp(Color.white, new Color(.62f, .55f, .46f), wet);
                }
            }
            for (int s = 0; s < Sides; s++)
            {
                tris[ti++] = 0; tris[ti++] = 1 + (s + 1) % Sides; tris[ti++] = 1 + s;
            }
            for (int r = 0; r < Rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = 1 + r * Sides + s, b = 1 + r * Sides + (s + 1) % Sides, d = 1 + (r + 1) * Sides + s, e = 1 + (r + 1) * Sides + (s + 1) % Sides;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                    tris[ti++] = b; tris[ti++] = e; tris[ti++] = d;
                }
            var mesh = new Mesh { name = "Island", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, colors = c, triangles = tris };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Island");
            go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Lit(new Color(1f, .9f, .66f));
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}
