// TideWall 3D — one player's HUD, drawn by their camera so it sits inside their split-screen viewport:
// health, level/XP, the powerplant and wall, phase, sand dollars, tidal cards, weapons, prompts (with the
// player's own key glyphs), crosshair (first person), menus.
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TideWall
{
    public class PlayerHud : MonoBehaviour
    {
        Player p;
        GameManager gm;
        Image hpFill, wallFill, hurt, tunnel, hitMarker, menuPanel, crossH, crossV, xpFill, coinIcon;
        TMP_Text nameText, hpText, coinText, phaseText, wallText, gunText, promptText, bannerTitle, bannerSub, statusText, toastText, menuTitle, menuBody, menuDetail, menuHelp, centerText, fpsText, levelText, cardsText, voteText, previewText;
        readonly List<Image> inkBlots = new();
        GridView grid;
        CardsView cardsView;
        TableView table;
        Image killMarker;
        ReticleHud reticle;
        float statusT;
        HudLine nameLine, hpLine, statusLine, coinLine, levelLine, cardsLine, voteLine, phaseLine, gunLine, gunLineText;

        /// <summary>Remembers what a line of text last showed (as a hash of its inputs), so it's rebuilt only on change.</summary>
        struct HudLine
        {
            int key; bool set;
            public bool Changed(int k) { if (set && k == key) return false; key = k; set = true; return true; }
        }
        float killT;
        float bannerT, toastT, hitT, fpsT, fpsAcc; int fpsFrames;
        Sprite blob, hole;

        public static PlayerHud Create(Player player)
        {
            var canvas = Ui.CanvasFor(player.Cam.HudCamera, $"HUD P{player.Index + 1}", player.Index);
            var hud = canvas.gameObject.AddComponent<PlayerHud>();
            hud.p = player; hud.gm = GameManager.I;
            hud.Build(canvas.transform);
            hud.gm.OnBanner += hud.ShowBanner;
            return hud;
        }

        void OnDestroy() { if (gm != null) gm.OnBanner -= ShowBanner; }

        void Build(Transform c)
        {
            var col = p.Color;
            blob = Ui.Radial(false); hole = Ui.Radial(true);
            // Overlays first (drawn underneath the HUD text)
            hurt = Ui.Fill(c, "Hurt", new Color(.8f, 0, 0, 0));
            hurt.sprite = hole;   // a red rim, so you can still see what's hitting you
            tunnel = Ui.Fill(c, "Tunnel", Color.clear);
            tunnel.sprite = hole; tunnel.color = new Color(0, 0, 0, 0);
            for (int i = 0; i < 7; i++)
            {
                var b = Ui.Image(c, "Ink", new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 300), new Color(.06f, .02f, .08f, 0));
                b.sprite = blob; inkBlots.Add(b);
            }

            // Top-left: who you are and your health (on a soft backing, drawn first)
            Ui.Image(c, "ShadeStats", new Vector2(0, 1), Vector2.zero, new Vector2(440, 76), Ui.Backing2);
            var tl = new Vector2(0, 1);
            Ui.Image(c, "Swatch", tl, new Vector2(18, -18), new Vector2(14, 14), col).rectTransform.pivot = tl;
            nameText = Ui.Text(c, "Name", tl, new Vector2(40, -12), new Vector2(300, 24), 18, TextAnchor.UpperLeft, Color.white);
            nameText.rectTransform.pivot = tl;
            hpFill = Ui.Bar(c, "HP", tl, new Vector2(18, -38), new Vector2(240, 16), new Color(.35f, .85f, .4f));
            hpFill.transform.parent.GetComponent<RectTransform>().pivot = tl;
            hpText = Ui.Text(c, "HPText", tl, new Vector2(266, -36), new Vector2(120, 22), 14, TextAnchor.UpperLeft, Color.white);
            hpText.rectTransform.pivot = tl;
            xpFill = Ui.Bar(c, "XP", tl, new Vector2(18, -58), new Vector2(240, 6), new Color(1f, .82f, .3f));
            xpFill.transform.parent.GetComponent<RectTransform>().pivot = tl;
            levelText = Ui.Text(c, "Level", tl, new Vector2(266, -53), new Vector2(220, 18), 13, TextAnchor.UpperLeft, new Color(1f, .9f, .55f));
            levelText.rectTransform.pivot = tl;
            statusText = Ui.Text(c, "Status", tl, new Vector2(18, -72), new Vector2(420, 60), 14, TextAnchor.UpperLeft, Color.white);
            statusText.rectTransform.pivot = tl;

            // Soft backings, so the HUD stays readable over anything in the world
            var shade = Ui.Backing2;
            Ui.Image(c, "ShadeTop", new Vector2(.5f, 1), Vector2.zero, new Vector2(470, 76), shade);
            Ui.Image(c, "ShadeCoins", new Vector2(1, 1), Vector2.zero, new Vector2(184, 52), shade);
            Ui.Image(c, "ShadeGuns", new Vector2(0, 0), Vector2.zero, new Vector2(350, 76), Ui.Backing);

            // Top-centre: phase, waves, wall
            var tc = new Vector2(.5f, 1);
            phaseText = Ui.Text(c, "Phase", tc, new Vector2(0, -10), new Vector2(560, 26), 19, TextAnchor.UpperCenter, Color.white);
            phaseText.rectTransform.pivot = tc;
            wallFill = Ui.Bar(c, "Plant", tc, new Vector2(-130, -40), new Vector2(260, 12), new Color(.4f, .95f, .45f));
            wallFill.transform.parent.GetComponent<RectTransform>().pivot = tc;
            wallFill.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            wallText = Ui.Text(c, "WallText", tc, new Vector2(0, -62), new Vector2(460, 20), 13, TextAnchor.UpperCenter, new Color(.9f, .88f, .8f));
            wallText.rectTransform.pivot = tc;

            // Top-right: the team purse
            var tr = new Vector2(1, 1);
            coinText = Ui.Text(c, "SandDollars", tr, new Vector2(-18, -12), new Vector2(200, 30), 22, TextAnchor.UpperRight, new Color(1f, .93f, .75f));
            coinText.rectTransform.pivot = tr;
            coinIcon = Ui.Image(c, "SandDollarIcon", tr, new Vector2(-18, -12), new Vector2(26, 26), Color.white);
            coinIcon.sprite = Ui.SandDollarIcon; coinIcon.rectTransform.pivot = tr;
            cardsText = Ui.Text(c, "Cards", tr, new Vector2(-18, -44), new Vector2(300, 120), 13, TextAnchor.UpperRight, Color.white);
            cardsText.rectTransform.pivot = tr;
            voteText = Ui.Text(c, "Vote", new Vector2(.5f, 1), new Vector2(0, -74), new Vector2(700, 24), 16, TextAnchor.UpperCenter, new Color(.6f, .95f, 1f));
            voteText.rectTransform.pivot = new Vector2(.5f, 1);
            previewBack = Ui.Image(c, "PreviewBack", new Vector2(.5f, 1), new Vector2(0, -94), new Vector2(200, 24), Ui.Backing2);
            previewBack.rectTransform.pivot = new Vector2(.5f, 1); previewBack.enabled = false;
            previewText = Ui.Text(c, "Preview", new Vector2(.5f, 1), new Vector2(0, -96), new Vector2(900, 22), 13, TextAnchor.UpperCenter, new Color(.85f, .9f, 1f, .9f));
            previewText.rectTransform.pivot = new Vector2(.5f, 1);

            // Bottom-left: weapons
            var bl = new Vector2(0, 0);
            gunText = Ui.Text(c, "Gun", bl, new Vector2(18, 16), new Vector2(520, 92), 16, TextAnchor.LowerLeft, Color.white);
            gunText.rectTransform.pivot = bl;

            // Bottom-centre: the hotbar (in its own group, put away while a menu's open), and what Interact does here
            hotbarRoot = Ui.Image(c, "Hotbar", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Color.clear).rectTransform;
            hotbarRoot.anchorMin = Vector2.zero; hotbarRoot.anchorMax = Vector2.one; hotbarRoot.offsetMin = hotbarRoot.offsetMax = Vector2.zero;
            for (int i = 0; i < HotbarSlots; i++)
            {
                var bg = Ui.Image(hotbarRoot, "HotbarSlot", new Vector2(.5f, 0), new Vector2(0, 62), new Vector2(HotbarSize, HotbarSize), HotbarIdle);
                bg.rectTransform.pivot = new Vector2(.5f, 0);
                var icon = Ui.Image(bg.transform, "Icon", new Vector2(.5f, .5f), Vector2.zero, new Vector2(HotbarSize - 8, HotbarSize - 8), Color.white);
                var key = Ui.Text(bg.transform, "Key", new Vector2(0, 1), new Vector2(4, -2), new Vector2(26, 16), 12, TextAnchor.UpperLeft, new Color(1, 1, 1, .85f));
                key.rectTransform.pivot = new Vector2(0, 1);
                hotbar.Add((bg, icon, key));
            }
            promptBack = Ui.Image(c, "PromptBack", new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(200, 32), Ui.Backing);
            promptBack.rectTransform.pivot = new Vector2(.5f, 0);
            promptText = Ui.Text(c, "Prompt", new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(700, 30), 18, TextAnchor.LowerCenter, new Color(1, .95f, .75f));
            promptText.rectTransform.pivot = new Vector2(.5f, 0);


            // Centre: banners, toasts, big state messages
            // (the centre message's band goes under the banner, so a banner's words are never covered)
            endBack = Ui.Image(c, "Center Back", new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 100), new Color(.02f, .035f, .07f, .78f));
            endBack.enabled = false;
            bannerBack = Ui.Image(c, "BannerBack", new Vector2(.5f, .685f), Vector2.zero, new Vector2(4000, 120), new Color(.02f, .04f, .09f, 0));
            bannerTitle = Ui.Text(c, "BannerTitle", new Vector2(.5f, .72f), Vector2.zero, new Vector2(1000, 60), 40, TextAnchor.MiddleCenter, Color.white);
            bannerSub = Ui.Text(c, "BannerSub", new Vector2(.5f, .64f), Vector2.zero, new Vector2(900, 40), 18, TextAnchor.MiddleCenter, new Color(.9f, .92f, 1));
            toastBack = Ui.Image(c, "ToastBack", new Vector2(.5f, .33f), Vector2.zero, new Vector2(200, 34), Color.clear);
            toastText = Ui.Text(c, "Toast", new Vector2(.5f, .33f), Vector2.zero, new Vector2(800, 30), 17, TextAnchor.MiddleCenter, Color.white);
            endShade = Ui.Image(c, "End Shade", new Vector2(.5f, .5f), Vector2.zero, new Vector2(6000, 6000), Color.clear);
            waypoint = new WaypointHud(c);   // after the banner band, so a banner never dims it
            centerText = Ui.Text(c, "Center", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 460), 26, TextAnchor.MiddleCenter, Color.white);
            hitMarker = Ui.Image(c, "Hit", new Vector2(.5f, .5f), Vector2.zero, new Vector2(18, 18), new Color(1, 1, 1, 0));
            hitMarker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            // First-person crosshair: a small plus in the player's colour
            crossH = Ui.Image(c, "CrossH", new Vector2(.5f, .5f), Vector2.zero, new Vector2(14, 2), Color.Lerp(col, Color.white, .5f));
            crossV = Ui.Image(c, "CrossV", new Vector2(.5f, .5f), Vector2.zero, new Vector2(2, 14), Color.Lerp(col, Color.white, .5f));
            fpsText = Ui.Text(c, "Fps", new Vector2(1, 0), new Vector2(-12, 8), new Vector2(120, 20), 12, TextAnchor.LowerRight, new Color(.8f, .9f, 1));
            fpsText.rectTransform.pivot = new Vector2(1, 0);

            // Menu panel
            // List menus sit to the right so you can see where you're walking
            menuPanel = Ui.Image(c, "Menu", new Vector2(1, .5f), new Vector2(-300, -10), new Vector2(560, 440), new Color(.05f, .08f, .15f, .88f));
            menuTitle = Ui.Text(menuPanel.transform, "Title", new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(520, 34), 22, TextAnchor.MiddleCenter, new Color(1, .85f, .4f));
            menuBody = Ui.Text(menuPanel.transform, "Body", new Vector2(.5f, .5f), new Vector2(0, 8), new Vector2(520, 320), 15, TextAnchor.MiddleLeft, Color.white);
            menuDetail = Ui.Text(menuPanel.transform, "Detail", new Vector2(.5f, 0), new Vector2(0, 44), new Vector2(520, 50), 13, TextAnchor.MiddleCenter, new Color(.8f, .85f, 1));
            menuHelp = Ui.Text(menuPanel.transform, "Help", new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(520, 22), 12, TextAnchor.MiddleCenter, new Color(.6f, .65f, .8f));
            grid = new GridView(c);
            cardsView = new CardsView(c);
            table = new TableView(c);
            reticle = new ReticleHud(c);
            killMarker = Ui.Image(c, "Kill", new Vector2(.5f, .5f), Vector2.zero, new Vector2(30, 30), new Color(1, .25f, .2f, 0));
            killMarker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        /// <summary>A big message across the middle, on a dark band. Longer words stay up longer, so they can be read.</summary>
        public void ShowBanner(string title, string sub)
        {
            bannerTitle.text = title; bannerSub.text = sub;
            bannerT = bannerShown = Mathf.Clamp(3.2f + (sub?.Length ?? 0) / 28f, 4f, 7.5f);
        }
        Image bannerBack;
        float bannerShown = 1;

        public void Toast(string msg, Color color)
        {
            toastText.text = msg; toastText.color = color; toastT = 2.6f;
            toastText.ForceMeshUpdate();
            toastBack.rectTransform.sizeDelta = new Vector2(toastText.preferredWidth + 34, 34);
        }
        Image toastBack, previewBack;
        string previewShown;

        /// <summary>A red X when your hit kills.</summary>
        public void KillMarker() { killT = .35f; }

        public void HitMarker(bool crit)
        {
            hitT = .15f;
            hitBig = crit ? 1.5f : 1;
            hitMarker.color = crit ? new Color(1, .85f, .2f, 1) : new Color(1, 1, 1, .9f);
            if (crit) Sfx.Play("crit", .7f, .05f);
        }
        float hitBig = 1;

        // ------------------------------------------------------------------ the fishing minigame, right of the crosshair
        Image fishTrack, fishMark, fishMeter;
        Image fishChest, fishHintBack, fishRod, fishStrain;
        TMP_Text fishHint;

        void UpdateFishing()
        {
            const float W = 360;
            var f = p.Fish;
            bool on = f.stage != FishStage.None;
            if (fishTrack == null)
            {
                if (!on) return;
                var c = transform.GetComponentInChildren<Canvas>().transform;
                var mid = new Vector2(.5f, .5f);
                // The water out in front of you, left to right: where the fish is, where your rod's leaning, and any treasure
                fishTrack = Ui.Image(c, "FishTrack", mid, new Vector2(0, -74), new Vector2(W, 26), new Color(.03f, .1f, .2f, .9f));
                Ui.Image(fishTrack.transform, "Middle", mid, Vector2.zero, new Vector2(2, 26), new Color(1, 1, 1, .15f));
                fishChest = Ui.Image(fishTrack.transform, "Treasure", mid, Vector2.zero, new Vector2(16, 16), new Color(1f, .75f, .15f));
                fishRod = Ui.Image(fishTrack.transform, "Rod", mid, Vector2.zero, new Vector2(10, 32), new Color(.4f, 1f, .55f));
                fishMark = Ui.Image(fishTrack.transform, "Fish", mid, Vector2.zero, new Vector2(24, 12), new Color(1f, .85f, .3f));
                // Brought in, then the strain on the line (its last stretch is the red)
                var left = new Vector2(0, .5f);
                var inBack = Ui.Image(c, "FishInBack", mid, new Vector2(0, -96), new Vector2(W, 7), new Color(0, 0, 0, .85f));
                fishMeter = Ui.Image(inBack.transform, "In", left, Vector2.zero, new Vector2(W, 7), new Color(.5f, .9f, 1f));
                fishMeter.rectTransform.pivot = left;
                var strainBack = Ui.Image(c, "FishStrainBack", mid, new Vector2(0, -110), new Vector2(W, 13), new Color(0, 0, 0, .85f));
                fishStrain = Ui.Image(strainBack.transform, "Strain", left, Vector2.zero, new Vector2(W, 13), Color.green);
                fishStrain.rectTransform.pivot = left;
                var danger = Ui.Image(strainBack.transform, "Danger", new Vector2(1, .5f), Vector2.zero, new Vector2(W * (1 - FishingGame.DangerTension), 13), new Color(1, .2f, .15f, .35f));
                danger.rectTransform.pivot = new Vector2(1, .5f);
                fishHintBack = Ui.Image(c, "FishHintBack", mid, new Vector2(0, -150), new Vector2(660, 34), Ui.Backing);
                fishHint = Ui.Text(c, "FishHint", mid, new Vector2(0, -150), new Vector2(620, 30), 18, TextAnchor.MiddleCenter, Color.white);
            }
            bool fight = f.stage == FishStage.Reeling;
            fishTrack.gameObject.SetActive(on && fight);
            fishMeter.transform.parent.gameObject.SetActive(on && fight);
            fishStrain.transform.parent.gameObject.SetActive(on && fight);
            fishHint.gameObject.SetActive(on);
            fishHintBack.gameObject.SetActive(on);
            if (!on) return;
            bool hasTreasure = f.treasure > FishView.NoTreasure;
            string want = f.stage switch
            {
                FishStage.Bite => $"<color=#fde68a><b>BITE!</b> {p.Glyph(Btn.Interact)}</color>",
                FishStage.Reeling => f.leaping ? "<color=#fca5a5><b>IT'S JUMPING: LET GO!</b></color>"
                                   : f.tension > FishingGame.DangerTension ? "<color=#fca5a5><b>THE LINE'S GOING!</b></color>"
                                   : hasTreasure ? "<color=#fde68a>Treasure! Lean over to it</color>"
                                   : f.tension < .1f ? "Slack: reel in or it'll throw the hook"
                                   : $"Lean against the fish · hold {p.Glyph(Btn.Fire)} to reel",
                _ => f.nibble ? "<color=#bfdbfe>A nibble… not yet</color>" : $"Wait for it…  {p.Glyph(Btn.Back)} gives up",
            };
            Ui.Set(fishHint, want);
            if (!fight) return;
            float half = W / 2;
            fishRod.rectTransform.anchoredPosition = new Vector2(f.rod * half, 0);
            fishMark.rectTransform.anchoredPosition = new Vector2(f.fish * half, f.leaping ? 16 : 0);
            // About to bolt: it flares red and swells, so you can get ready
            fishMark.color = f.warning || f.leaping ? new Color(1, .25f, .2f) : new Color(1f, .85f, .3f);
            fishMark.rectTransform.sizeDelta = f.warning ? new Vector2(32, 16) : new Vector2(24, 12);
            fishChest.enabled = hasTreasure;
            if (hasTreasure)
            {
                fishChest.rectTransform.anchoredPosition = new Vector2(f.treasure * half, 0);
                fishChest.color = Color.Lerp(new Color(.8f, .55f, .1f), new Color(1, 1, .6f), f.treasureFill);
            }
            fishMeter.rectTransform.sizeDelta = new Vector2(Mathf.Clamp01(f.progress) * W, 7);
            fishStrain.rectTransform.sizeDelta = new Vector2(Mathf.Clamp01(f.tension) * W, 13);
            fishStrain.color = f.tension > FishingGame.DangerTension ? new Color(1, .25f, .2f) : Color.Lerp(new Color(.4f, .9f, .5f), new Color(1, .8f, .25f), f.tension / FishingGame.DangerTension);
        }

        Image[] wallCells;
        GameObject scope;

        /// <summary>One cell per wall section, left to right as you look out to sea from town: green to red as it's
        /// battered, dark when it's down, flashing white as it's hit. You can see which part of the wall is in trouble.</summary>
        void UpdateWallStrip()
        {
            if (gm.Wall == null || gm.World == null) return;
            var sections = gm.Wall.Sections;
            if (wallCells == null)
            {
                wallCells = new Image[sections.Count];
                float w = 300f / Mathf.Max(1, sections.Count);
                for (int i = 0; i < wallCells.Length; i++)
                    wallCells[i] = Ui.Image(transform.GetComponentInChildren<Canvas>().transform, "WallCell", new Vector2(.5f, 1), new Vector2(-150 + (i + .5f) * w, -57), new Vector2(w - 1, 6), Color.green);
            }
            for (int i = 0; i < wallCells.Length && i < sections.Count; i++)
            {
                var s = sections[i];
                float f = s.hp / Mathf.Max(1, s.max);
                var col = s.breached ? new Color(.1f, .08f, .08f, .9f)
                        : f > .6f ? Color.Lerp(new Color(.95f, .8f, .2f), new Color(.35f, .85f, .4f), (f - .6f) / .4f)
                        : Color.Lerp(new Color(.95f, .25f, .2f), new Color(.95f, .8f, .2f), f / .6f);
                float flash = Mathf.Clamp01(1 - (Time.time - s.hitAt) / .25f);
                wallCells[i].color = Color.Lerp(col, Color.white, flash);
            }
        }

        /// <summary>Fully scoped in with a long scope, you look down the tube: a dark ring in your own viewport.</summary>
        void UpdateScope()
        {
            bool on = p.ScopedIn;
            if (scope == null) { if (!on) return; scope = MakeScope(); }
            if (scope.activeSelf != on) scope.SetActive(on);
        }

        GameObject MakeScope()
        {
            var canvas = transform.GetComponentInChildren<Canvas>().transform;
            const int Size = 256;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = new Vector2(x - Size / 2f + .5f, y - Size / 2f + .5f).magnitude / (Size / 2f);
                    tex.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.8f, .96f, r))));
                }
            tex.Apply();
            float h = ((RectTransform)canvas).rect.height;
            var ring = Ui.Image(canvas, "Scope", new Vector2(.5f, .5f), Vector2.zero, new Vector2(h, h), Color.white);
            ring.sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f));
            ring.raycastTarget = false;
            foreach (float side in new[] { -1f, 1f })
                Ui.Image(ring.transform, "ScopeSide", new Vector2(.5f, .5f), new Vector2(side * (h / 2 + 1500), 0), new Vector2(3000, h), Color.black);
            ring.transform.SetAsFirstSibling();
            return ring.gameObject;
        }

        const int HotbarSlots = 7;
        const float HotbarSize = 52, HotbarGap = 6;
        static readonly string[] PadSlots = { "▲", "►", "▼", "◄", "" };
        static readonly Color HotbarIdle = new(.02f, .035f, .07f, .85f), HotbarPicked = new(.98f, .8f, .3f, .85f);
        readonly List<(Image bg, Image icon, TMP_Text key)> hotbar = new();
        RectTransform hotbarRoot;
        Image endBack;
        string centerShown;
        Image endShade, promptBack;
        WaypointHud waypoint;
        static readonly Vector3[] corners = new Vector3[4];

        /// <summary>Where a banner's band and words are (canvas y, low to high), while one's showing; (0, 0) otherwise.</summary>
        (float, float) BannerBand()
        {
            if (bannerT <= .05f || bannerTitle.color.a <= .02f) return (0, 0);
            var canvas = (RectTransform)hotbarRoot.parent;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var r in new[] { bannerBack.rectTransform, bannerTitle.rectTransform, bannerSub.rectTransform })
            {
                r.GetWorldCorners(corners);
                foreach (var corner in corners) { float y = canvas.InverseTransformPoint(corner).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            }
            return (lo, hi);
        }
        string shownPrompt = "";
        float promptPop;

        /// <summary>Tests: the words on this player's waypoint, or null when it isn't showing.</summary>
        public string WaypointShowing => waypoint.Showing;
        /// <summary>Tests: the hotbar's out (it's put away while a menu is open).</summary>
        public bool HotbarShowing => hotbarRoot.gameObject.activeSelf;

        /// <summary>The Interact prompt sits on a dark pill sized to its words, and pops when it changes, so you
        /// notice there's something to do here.</summary>
        void UpdatePrompt(float dt)
        {
            string text = Prompt();
            if (text != shownPrompt)
            {
                bool fresh = shownPrompt.Length == 0 || text.Length == 0 || text.Split(' ').Length < 2 || shownPrompt.Split('(')[0] != text.Split('(')[0];
                shownPrompt = text;
                promptText.text = text;
                promptText.ForceMeshUpdate();
                promptBack.rectTransform.sizeDelta = new Vector2(promptText.preferredWidth + 34, 32);
                if (fresh && text.Length > 0) { promptPop = 1; Sfx.Play("ui", .18f, .1f); }
            }
            promptBack.enabled = text.Length > 0;
            promptPop = Mathf.MoveTowards(promptPop, 0, dt * 6);
            float s = 1 + promptPop * promptPop * .14f;
            promptText.rectTransform.localScale = promptBack.rectTransform.localScale = new Vector3(s, s, 1);
        }

        /// <summary>A picture of everything you can hold: your guns by their number, the melee weapon, and what you're carrying.</summary>
        void UpdateHotbar()
        {
            int n = 0;
            void Slot(string model, string key, bool picked, bool dim)
            {
                if (n >= hotbar.Count) return;
                var (bg, icon, label) = hotbar[n++];
                bg.gameObject.SetActive(true);
                bg.color = picked ? HotbarPicked : HotbarIdle;
                icon.sprite = Icons.For(model);
                icon.color = icon.sprite == null ? Color.clear : dim ? new Color(1, 1, 1, .35f) : Color.white;
                Ui.Set(label, key);
            }
            for (int i = 0; i < gm.DB.gunSlots; i++)
            {
                var g = i < p.Loadout.Count ? gm.DB.Gun(p.Loadout[i]) : null;
                string key = p.UsesMouse ? (i + 1).ToString() : i < PadSlots.Length ? PadSlots[i] : "";
                Slot(g?.model, key, g != null && g == p.Gun && !p.GunsLocked, p.GunsLocked);
            }
            Slot(p.Melee.model, p.Glyph(Btn.Melee).Trim('[', ']'), false, false);
            if (p.CarryCount > 0 && p.Carrying.Count > 0 && p.Carrying[^1] is Corpse corpse) Slot(corpse.Def.model, $"x{p.CarryCount}", false, false);
            int shown = n;
            for (; n < hotbar.Count; n++) hotbar[n].bg.gameObject.SetActive(false);
            float width = shown * HotbarSize + (shown - 1) * HotbarGap;
            for (int i = 0; i < shown; i++) hotbar[i].bg.rectTransform.anchoredPosition = new Vector2(-width / 2 + HotbarSize / 2 + i * (HotbarSize + HotbarGap), 62);
        }

        void Update()
        {
            if (p == null) { Destroy(gameObject); return; }
            float dt = Time.unscaledDeltaTime;
            var phases = gm.Phases;
            var ph = phases.Current;

            // Each line is rebuilt only when what it shows changes (building strings every frame churns memory and
            // makes TextMeshPro regenerate its mesh); bars and colours are cheap and update every frame.
            if (nameLine.Changed(System.HashCode.Combine(p.Name, p.Nick, p.DeviceName)))
                nameText.text = $"<b>{p.Name}</b>{(string.IsNullOrEmpty(p.Nick) ? "" : " · " + p.Nick)}  <size=12><color=#cbd5e1>{p.DeviceName}</color></size>";
            hpFill.fillAmount = Mathf.Clamp01(p.Hp / p.MaxHp);
            hpFill.color = p.Hp / p.MaxHp > .5f ? new Color(.35f, .85f, .4f) : p.Hp / p.MaxHp > .25f ? new Color(.95f, .8f, .2f) : new Color(.95f, .3f, .25f);
            int hp = Mathf.CeilToInt(p.Hp), maxHp = Mathf.RoundToInt(p.MaxHp);
            if (hpLine.Changed(System.HashCode.Combine(hp, maxHp))) hpText.text = $"{hp}/{maxHp}";

            int statusKey = p.Wet > .2f ? 1 : 0;
            foreach (var kv in p.Statuses.Active) statusKey = System.HashCode.Combine(statusKey, kv.Key, Mathf.CeilToInt(kv.Value));
            if (statusLine.Changed(statusKey))
            {
                var sb = new StringBuilder();
                foreach (var kv in p.Statuses.Active)
                {
                    int mood = StatusEffects.Mood(kv.Key);
                    sb.Append($"<color={(mood > 0 ? "#86efac" : mood < 0 ? "#fca5a5" : "#d4d4d8")}>{StatusEffects.Label(kv.Key)} {kv.Value:0}s</color>  ");
                }
                if (p.Wet > .2f) sb.Append("<color=#93c5fd>WET</color>");
                statusText.text = sb.ToString();
            }
            if (coinLine.Changed(gm.SandDollars))
            {
                coinText.text = gm.SandDollars.ToString();
                coinText.ForceMeshUpdate();
                coinIcon.rectTransform.anchoredPosition = new Vector2(-24 - coinText.preferredWidth, -14);   // just left of the number
            }
            xpFill.fillAmount = Mathf.Clamp01(p.Xp / (float)Mathf.Max(1, p.XpNext));
            if (levelLine.Changed(System.HashCode.Combine(p.Level, p.StatPoints, p.PendingMods, p.Glyph(Btn.Stats))))
                levelText.text = $"Lv {p.Level}" + (p.StatPoints > 0 ? $"  <color=#fde68a>+{p.StatPoints} pt {p.Glyph(Btn.Stats)}</color>" : "") +
                                 (p.PendingMods > 0 ? "  <color=#86efac>MOD!</color>" : "");

            int cardsKey = 0;
            foreach (var a in gm.Cards.Actives) cardsKey = System.HashCode.Combine(cardsKey, a.def.id, a.wavesLeft);
            if (cardsLine.Changed(cardsKey))
            {
                var cards = new StringBuilder();
                foreach (var a in gm.Cards.Actives)
                    cards.Append($"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(a.def.color, Color.white, .35f))}>{a.def.displayName}</color> <color=#cbd5e1>{a.wavesLeft} wave{(a.wavesLeft == 1 ? "" : "s")}</color>\n");
                cardsText.text = cards.ToString();
            }
            bool voting = gm.Cards.Draft != null && gm.State == GameState.Playing;
            bool voted = gm.Cards.Votes.ContainsKey(p.Index);
            int draftLeft = Mathf.CeilToInt(gm.Cards.DraftLeft);
            if (voteLine.Changed(System.HashCode.Combine(voting, voted, gm.Cards.Votes.Count, gm.Players.Count, draftLeft, p.Glyph(Btn.Stats))))
                voteText.text = !voting ? "" : voted
                    ? $"Tidal card vote: {gm.Cards.Votes.Count}/{gm.Players.Count} voted · {draftLeft}s"
                    : $"TIDAL CARD VOTE · {draftLeft}s · {p.Glyph(Btn.Stats)} to vote";

            var heading = gm.State != GameState.MainMenu ? gm.Level.Heading() : null;
            if (heading != null) { if (phaseLine.Changed(heading.GetHashCode())) phaseText.text = heading; }
            else if (gm.Assault && gm.State != GameState.MainMenu)
            {
                var ex = gm.Expedition;
                if (phaseLine.Changed(System.HashCode.Combine(ex.StageIndex, gm.EnemiesLeft)))
                    phaseText.text = $"<b>Part {ex.Part.numeral} · {ex.Stage.title}</b> · {gm.EnemiesLeft} creatures";
            }
            else if (ph != null && gm.State != GameState.MainMenu)
            {
                int timeLeft = phases.TimeLeft >= 0 ? Mathf.CeilToInt(phases.TimeLeft) : -1;
                if (phaseLine.Changed(System.HashCode.Combine(phases.Day, ph.displayName, timeLeft, gm.Waves.Wave, gm.Waves.WaveCount, gm.EnemiesLeft)))
                {
                    string timing = timeLeft >= 0 ? $" · {timeLeft}s" : "";
                    string waves = gm.Waves.WaveCount > 0 ? $" · Wave {Mathf.Min(gm.Waves.Wave + 1, gm.Waves.WaveCount)}/{gm.Waves.WaveCount} · {gm.EnemiesLeft} left" : "";
                    phaseText.text = $"<b>Day {phases.Day} · {ph.displayName}</b>{timing}{waves}";
                }
            }
            // The bar and line under it: Part I the powerplant and the wall, Part II the objective and the tide clock
            float status = gm.Level.StatusFraction();
            wallFill.fillAmount = status;
            wallFill.color = gm.Assault ? Color.Lerp(new Color(1f, .3f, .25f), new Color(.45f, .85f, 1f), Mathf.Clamp01(status * 3))
                           : status > .5f ? new Color(.4f, .95f, .45f) : status > .3f ? new Color(.95f, .8f, .2f) : new Color(1f, .3f, .25f);
            // (Built as words by the level, so it's refreshed a few times a second rather than every frame)
            statusT -= dt;
            if (statusT <= 0) { statusT = .2f; Ui.Set(wallText, gm.Level.StatusLine()); }
            UpdateWallStrip();
            UpdateFishing();
            UpdateScope();

            bool reloading = p.ReloadProgress >= 0;
            int perfect = Mathf.RoundToInt(p.PerfectBonus * 100), weight = Mathf.RoundToInt(p.CarryWeight);
            int gunKey = System.HashCode.Combine(p.GunsLocked, p.Gun.id, reloading, p.Ammo, p.MagSize, perfect, p.Melee.id, System.HashCode.Combine(p.CarryCount, weight, p.Glyph(Btn.Fire), p.LoadoutVersion));
            if (gunLine.Changed(gunKey)) UpdateHotbar();
            if (gunLineText.Changed(gunKey))
                gunText.text = (p.GunsLocked ? $"<color=#94a3b8><b>{p.Gun.displayName}</b>  holstered until wave {gm.DB.gunsUnlockWave}</color>\n"
                                             : $"<b>{p.Gun.displayName}</b>  {(reloading ? "reloading…" : $"{p.Ammo}/{p.MagSize}")}" +
                                               (perfect > 0 ? $"  <color=#fcd34d>PERFECT +{perfect}%</color>" : "") + "\n") +
                               $"<color=#cbd5e1>{p.Melee.displayName}</color>" +
                               (p.CarryCount > 0 ? $"\n<color=#fde68a>Carrying {p.CarryCount} (weight {weight}/{Player.MaxCarry:0}) · {p.Glyph(Btn.Fire)} throw</color>" : "");

            UpdateCaller();
            UpdatePrompt(dt);
            var (avoidMin, avoidMax) = BannerBand();
            waypoint.Update(p, gm, !p.IsOut && !p.IsDowned && !p.IsCaller && p.ShownMenu == null && gm.State == GameState.Playing, dt, avoidMin, avoidMax);
            bool menuUp = p.ShownMenu != null;
            if (hotbarRoot.gameObject.activeSelf == menuUp) hotbarRoot.gameObject.SetActive(!menuUp);   // the menu has the bottom of the screen

            bannerT -= dt; toastT -= dt; hitT -= dt;
            float bannerA = Mathf.Clamp01(bannerT / .4f) * Mathf.Clamp01((bannerShown - bannerT) / .12f + .2f);   // a quick fade in, a short fade out
            SetAlpha(bannerTitle, bannerA); SetAlpha(bannerSub, bannerA);
            bannerBack.color = new Color(.02f, .04f, .09f, Mathf.Clamp01(bannerA * 1.6f) * .85f);   // the band stays darker than the words while both fade
            float bannerPop = 1 + Mathf.Pow(Mathf.Clamp01(1 - (bannerShown - bannerT) / .25f), 2) * .25f;
            bannerTitle.rectTransform.localScale = new Vector3(bannerPop, bannerPop, 1);
            float toastA = menuUp ? 0 : Mathf.Clamp01(toastT);   // (nor does a toast show through a menu)
            SetAlpha(toastText, toastA);
            var tb = Ui.Backing; tb.a *= toastA; toastBack.color = tb;
            var hc = hitMarker.color; hc.a = Mathf.Clamp01(hitT / .15f); hitMarker.color = hc;
            // The markers pop, then settle: a weak point's bigger still, and a kill's is biggest
            hitMarker.rectTransform.localScale = Vector3.one * (hitBig + Mathf.Clamp01(hitT / .15f) * .5f);
            killMarker.rectTransform.localScale = Vector3.one * (1 + Mathf.Clamp01(killT / .35f) * .8f);
            killT -= dt;
            killMarker.color = new Color(1, .25f, .2f, Mathf.Clamp01(killT / .35f));
            killMarker.rectTransform.localScale = Vector3.one * (1 + Mathf.Clamp01(killT / .35f) * .6f);
            // The crosshair spreads as you fire, then settles
            float spread = 14 + p.FireHeat * 16;
            crossH.rectTransform.sizeDelta = new Vector2(spread, 2); crossV.rectTransform.sizeDelta = new Vector2(2, spread);
            bool cardsOpen = p.ShownMenu != null && p.ShownMenu.Layout == MenuLayout.Cards;
            Ui.Set(previewText, cardsOpen || gm.Level.HoldLook != null ? "" : gm.Waves.Preview);
            if (previewShown != previewText.text)
            {
                // The line under the heading gets its own backing, just as wide as the words
                previewShown = previewText.text;
                previewBack.enabled = !string.IsNullOrEmpty(previewShown);
                if (previewBack.enabled) { previewText.ForceMeshUpdate(); previewBack.rectTransform.sizeDelta = new Vector2(previewText.preferredWidth + 24, 24); }
            }
            if (cardsOpen) { voteText.text = ""; voteLine = default; SetAlpha(bannerTitle, 0); SetAlpha(bannerSub, 0); bannerBack.color = Color.clear; }   // the cards have the screen
            bool cross = !p.IsOut && !p.IsCaller && p.ShownMenu == null && gm.State == GameState.Playing;
            crossH.enabled = crossV.enabled = cross;
            fpsText.enabled = Settings.Current.showFps;
            if (fpsText.enabled)
            {
                fpsFrames++; fpsAcc += dt; fpsT -= dt;
                if (fpsT <= 0) { fpsText.text = $"{fpsFrames / Mathf.Max(.001f, fpsAcc):0} fps"; fpsT = .5f; fpsFrames = 0; fpsAcc = 0; }
            }
            // The reticle: the screen centre in first person, the aim point from above
            var reticlePos = Vector2.zero;
            if (!p.FirstPerson && p.Cam.Camera != null)
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, p.AimScreen, p.Cam.Camera, out reticlePos);
            if (hitT > 0) hitMarker.rectTransform.anchoredPosition = reticlePos;
            killMarker.rectTransform.anchoredPosition = reticlePos;
            reticle.Update(p, gm, reticlePos, !p.IsOut && !p.IsDowned && !p.IsCaller && gm.State == GameState.Playing && (p.ShownMenu == null || p.ShownMenu.Layout == MenuLayout.List), dt);

            // Hit: the rim flashes. Low on health: it beats, faster the lower you are
            float low = p.IsCaller || p.IsOut ? 0 : Mathf.Clamp01(1 - p.Hp / p.MaxHp / .3f);
            float beat = low > 0 ? low * (.18f + .14f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.Lerp(3, 6, low))), 6)) : 0;
            hurt.color = new Color(.85f, 0, 0, Mathf.Clamp01(Mathf.Clamp01(p.HurtFlash) * .85f + (p.IsDowned ? .35f : beat)));
            tunnel.color = new Color(0, 0, 0, p.Statuses.Has(StatusType.Tunnel) ? .97f : 0);
            UpdateInk();
            UpdateMenu();
            Ui.Set(centerText, CenterMessage());
            if (centerShown != centerText.text)
            {
                // The big messages (game over, you're down) sit on their own dark band: the end tints alone can be pale
                centerShown = centerText.text;
                endBack.enabled = !string.IsNullOrEmpty(centerShown);
                if (endBack.enabled) { centerText.ForceMeshUpdate(); endBack.rectTransform.sizeDelta = new Vector2(4000, centerText.preferredHeight + 56); }
            }
            endShade.color = gm.State == GameState.GameOver ? gm.Level.GameOverTint(p) : Color.clear;
        }

        TMP_Text callerText;

        /// <summary>Tide Caller: brine in place of health, the creatures on offer in place of the guns, and what the buttons do.</summary>
        void UpdateCaller()
        {
            bool on = p.IsCaller && gm.Level is Lighthouse;
            if (callerText == null)
            {
                if (!on) return;
                callerText = Ui.Text(transform.GetComponentInChildren<Canvas>().transform, "Caller", new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(1180, 92), 16, TextAnchor.LowerCenter, Color.white);
                callerText.rectTransform.pivot = new Vector2(.5f, 0);
            }
            callerText.gameObject.SetActive(on);
            if (!on) return;
            var l = (Lighthouse)gm.Level;
            hpFill.fillAmount = Mathf.Clamp01(l.Brine / Mathf.Max(1, l.MaxBrine));
            hpFill.color = new Color(.3f, .85f, .85f);
            xpFill.fillAmount = 0;
            Ui.Set(nameText, "<b>TIDE CALLER</b>");
            Ui.Set(hpText, $"Brine {Mathf.FloorToInt(l.Brine)}/{Mathf.RoundToInt(l.MaxBrine)}");
            Ui.Set(levelText, ""); Ui.Set(gunText, ""); Ui.Set(statusText, "");
            foreach (var slot in hotbar) slot.bg.gameObject.SetActive(false);
            nameLine = hpLine = levelLine = gunLine = gunLineText = statusLine = default;   // (they rebuild if the conch is put down)
            var sb = new StringBuilder();
            if (l.Ridden == null)
                foreach (var e in l.Roster())
                {
                    string colour = e == l.Pick ? "#fde68a" : l.Brine >= e.cost ? "#e2e8f0" : "#64748b";
                    sb.Append(e == l.Pick ? $"<color={colour}><b>[{e.displayName} {e.cost}]</b></color>   " : $"<color={colour}>{e.displayName} {e.cost}</color>   ");
                }
            else sb.Append($"<color=#fde68a><b>Driving a {l.Ridden.Def.displayName}</b></color>  {Mathf.CeilToInt(l.Ridden.Hp)} HP");
            Ui.Set(callerText, $"{sb}\n<size=14><color=#cbd5e1>{l.CallerHelp(p)}</color></size>");
        }

        string Prompt()
        {
            if (p.ShownMenu != null || gm.State != GameState.Playing || p.IsCaller) return "";
            return p.PromptText().Replace("{btn}", p.Glyph(Btn.Interact));
        }

        string CenterMessage()
        {
            if (Rebinder.Listening != null && p.ShownMenu != null)
                return $"<b>Press the new key or button</b>\n{Rebinder.Listening}\n<size=16>Esc cancels</size>";
            if (gm.State == GameState.GameOver)
            {
                string retry = Net.IsClient ? "Waiting for the host to start a new run" : $"{p.Glyph(Btn.Interact)} New run";
                var rec = gm.RunRecord;
                string best = rec != null && gm.Level.GameOverStats(p) == null ? $"\n<size=16>Runs: {rec.runs} · best day {rec.bestDay} · best level {rec.bestLevel}</size>" : "";
                string reached = gm.Level.ReachedLine(p) ?? (gm.Assault ? $"The expedition reached {gm.Expedition.Stage.title}" : $"You held out until day {gm.Phases.Day}");
                string stats = gm.Level.GameOverStats(p) is { } line ? $"\n<size=20>{line}</size>" : "";
                return $"<size=72><b>{gm.Level.GameOverTitle(p) ?? "RUN OVER"}</b></size>\n{gm.GameOverReason}\n{reached} (level {p.Level}).{stats}{best}\n\n" +
                       $"<size=20>{retry} · {p.Glyph(Btn.Back)} {(Net.IsClient ? "Leave" : "Main menu")}</size>";
            }
            if (Net.IsClient && !Net.Client.Connected) return "<b>Connection lost</b>\nReturning to the main menu…";
            if (!p.Connected) return "<b>Controller disconnected</b>\nReconnect it to keep playing";
            if (p.IsOut) return "<b>You bled out</b>\nYou'll be back next phase";
            if (p.IsDowned) return $"<b>You're down!</b>\nA teammate can hold Interact to revive you\n<size=20>{p.BleedLeft:0}s</size>";
            return "";
        }

        void UpdateInk()
        {
            float ink = p.Statuses.Remaining(StatusType.InkVision);
            for (int i = 0; i < inkBlots.Count; i++)
            {
                var b = inkBlots[i];
                if (ink > 0 && b.color.a < .05f)
                {
                    b.rectTransform.anchoredPosition = new Vector2(Random.Range(-420f, 420f), Random.Range(-220f, 220f));
                    b.rectTransform.sizeDelta = Vector2.one * Random.Range(220f, 420f);
                }
                b.color = new Color(.06f, .02f, .08f, Mathf.Clamp01(ink) * .93f);
            }
        }

        /// <summary>What's under this screen point in the menu that's showing: an item, a tab (Menu.TabBase + index), or -1.</summary>
        public int MenuHit(Vector2 screen)
        {
            var m = p.ShownMenu;
            var cam = p.Cam != null ? p.Cam.Camera : null;
            if (m == null || cam == null) return -1;
            switch (m.Layout)
            {
                case MenuLayout.Grid: return grid.Hit(m, screen, cam);
                case MenuLayout.Cards: return cardsView.Hit(m, screen, cam);
                case MenuLayout.Table: return table.Hit(m, screen, cam);
                default:
                    int line = TMP_TextUtilities.FindIntersectingLine(menuBody, screen, cam);
                    return line < 0 ? -1 : m.First + line;
            }
        }

        /// <summary>Tests: where a shop card is on screen.</summary>
        public Vector2 GridScreenOf(int index) => grid.ScreenOf(index, p.Cam.Camera);

        void UpdateMenu()
        {
            var m = p.ShownMenu;
            menuPanel.gameObject.SetActive(m != null && m.Layout == MenuLayout.List);
            if (m != null && m.Layout == MenuLayout.Grid) grid.Show(m, p, gm); else grid.Hide();
            if (m != null && m.Layout == MenuLayout.Cards) cardsView.Show(m, p, gm); else cardsView.Hide();
            if (m != null && m.Layout == MenuLayout.Table) table.Show(m, p, gm); else table.Hide();
            if (m == null || m.Layout != MenuLayout.List) return;
            menuTitle.text = m.System ? m.Title : $"{m.Title}   <size=16><color=#fde68a>{gm.SandDollars} sand dollars</color></size>";
            menuBody.text = Render(m, 14);
            var cur = m.Current;
            string why = cur?.Blocked?.Invoke();
            menuDetail.text = cur == null ? "" : m.System && why != null ? $"<color=#fca5a5>{why}</color>" : cur.Detail;
            string nav = p.UsesMouse ? "Hover / arrows" : "D-pad";
            string adj = cur?.OnAdjust != null ? " · left/right change" : "";
            menuHelp.text = $"{nav} choose{adj} · {(p.UsesMouse ? "click or " : "")}{p.Glyph(Btn.Interact)} pick · {(p.UsesMouse ? "right-click or " : "")}{p.Glyph(Btn.Back)} {(m.Parent != null ? "back" : "close")}";
        }

        /// <summary>A menu as rich text rows (also used by the main menu): headers, the selection, values on the right.</summary>
        public static string Render(Menu m, int rows, int labelWidth = 34)
        {
            var sb = new StringBuilder();
            int first = m.Window(rows);
            for (int i = first; i < Mathf.Min(m.Items.Count, first + rows); i++)
            {
                var it = m.Items[i];
                if (it.Header) { sb.Append($"<color=#93c5fd><b>{it.Label}</b></color>\n"); continue; }
                bool sel = i == m.Selected;
                bool blocked = it.Blocked?.Invoke() != null;
                string label = it.Label.Length > labelWidth ? it.Label.Substring(0, labelWidth) : it.Label;
                string colour = blocked ? "#94a3b8" : sel ? "#fde68a" : "#ffffff";
                // <pos> is a TextMeshPro tab stop: the values line up in a column whatever the labels' widths
                string row = $"<color={colour}>{(sel ? "► " : "   ")}{label}<pos=58%>{it.Right}</color>";
                sb.Append(sel ? $"<mark=#fde68a1c>{row}      </mark>\n" : row + "\n");
            }
            return sb.ToString();
        }

        static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
    }
}
