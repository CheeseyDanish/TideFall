// TideWall 3D — the waypoint: a marker over the next thing to do (Level.Waypoint), with a few words and how far it
// is. Off screen, it sits at the edge with an arrow pointing the way. It steps aside once you're there (the
// Interact prompt takes over) and while a menu's open. Each player's own, in their own viewport (CLAUDE.md R8).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TideWall
{
    public class WaypointHud
    {
        const float Near = 4, Refresh = .25f;
        static readonly Color Gold = new(1f, .82f, .3f), Alert = new(1f, .4f, .3f);
        readonly RectTransform canvas, root;
        readonly Image diamond, arrow, back;
        readonly TMP_Text label;
        string what;
        Vector3 at;
        float refreshT, shownFor;
        int shownMetres = -1;
        string shownWhat;

        /// <summary>What the waypoint is showing now (tests), or null.</summary>
        public string Showing => root.gameObject.activeSelf ? what : null;

        public WaypointHud(Transform parent)
        {
            canvas = (RectTransform)parent;
            var mid = new Vector2(.5f, .5f);
            root = Ui.Image(parent, "Waypoint", mid, Vector2.zero, Vector2.zero, Color.clear).rectTransform;
            arrow = Ui.Image(root, "Arrow", mid, Vector2.zero, new Vector2(14, 14), Gold);
            diamond = Ui.Image(root, "Diamond", mid, Vector2.zero, new Vector2(15, 15), Gold);
            diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Image(diamond.transform, "Hole", mid, Vector2.zero, new Vector2(7, 7), new Color(.05f, .07f, .12f, .9f));
            back = Ui.Image(root, "Back", mid, new Vector2(0, -24), new Vector2(120, 22), Ui.Backing);
            label = Ui.Text(root, "Label", mid, new Vector2(0, -24), new Vector2(400, 22), 14, TextAnchor.MiddleCenter, Color.white);
            foreach (var g in root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            root.gameObject.SetActive(false);
        }

        /// <param name="avoidMin">With avoidMax: a band of the screen (canvas y) to keep out of, such as a banner's words.</param>
        /// <summary>A teammate is down: getting to them comes before anything the level wants. The nearest one.</summary>
        static string Revive(Player p, GameManager gm, out Vector3 at)
        {
            at = default;
            Player best = null; float bestD = float.MaxValue;
            foreach (var o in gm.Players.All)
            {
                if (o == p || !o.IsDowned || o.IsOut || o.IsCaller) continue;
                float d = (o.transform.position - p.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = o; }
            }
            if (best == null) return null;
            at = best.transform.position + Vector3.up * 1.2f;
            return $"Revive {best.Name}!";
        }

        public void Update(Player p, GameManager gm, bool allowed, float dt, float avoidMin = 0, float avoidMax = 0)
        {
            if ((refreshT -= dt) <= 0)
            {
                refreshT = Refresh;
                what = allowed && gm.Level != null ? Revive(p, gm, out at) ?? gm.Level.Waypoint(p, out at) : null;
            }
            var cam = p.Cam != null ? p.Cam.Camera : null;
            var flat = at - p.transform.position; flat.y = 0;
            bool on = allowed && what != null && cam != null && flat.magnitude > Near;
            if (root.gameObject.activeSelf != on) { root.gameObject.SetActive(on); shownFor = 0; }
            if (!on) return;
            shownFor += dt;

            // Where it is on this player's part of the screen. Behind you, it goes to the side you'd turn towards
            var v = cam.WorldToViewportPoint(at);
            var size = canvas.rect.size;
            var pos = new Vector2((v.x - .5f) * size.x, (v.y - .5f) * size.y);
            if (v.z < 0)
            {
                var side = cam.transform.InverseTransformPoint(at);
                pos = new Vector2(side.x >= 0 ? size.x : -size.x, 0);
            }
            // Kept clear of the heading at the top and the hotbar and prompt at the bottom
            float top = size.y / 2 - 130, bottom = -size.y / 2 + 170, sideRoom = size.x / 2 - 80;
            bool edge = v.z < 0 || Mathf.Abs(pos.x) > sideRoom || pos.y > top || pos.y < bottom;
            if (edge)
            {
                float mid = (top + bottom) / 2, half = (top - bottom) / 2;
                var d = new Vector2(pos.x, pos.y - mid);
                float fit = Mathf.Min(sideRoom / Mathf.Max(1, Mathf.Abs(d.x)), half / Mathf.Max(1, Mathf.Abs(d.y)));
                pos = new Vector2(d.x * Mathf.Min(1, fit), mid + d.y * Mathf.Min(1, fit));
            }
            // A banner's up: step below its words rather than sit on them
            if (avoidMax > avoidMin && pos.y > avoidMin - 34 && pos.y < avoidMax + 14) pos.y = Mathf.Max(bottom, avoidMin - 34);
            root.anchoredPosition = pos;

            bool urgent = what.EndsWith("!");
            var col = urgent ? Color.Lerp(Alert, Color.white, .5f + .5f * Mathf.Sin(Time.unscaledTime * 10)) : Gold;
            diamond.color = arrow.color = col;
            // A pop when it first appears, then a gentle bob so the eye finds it
            float pop = 1 + Mathf.Clamp01(1 - shownFor / .25f) * .6f;
            diamond.rectTransform.localScale = Vector3.one * pop;
            diamond.rectTransform.anchoredPosition = new Vector2(0, edge ? 0 : Mathf.Sin(Time.unscaledTime * 4) * 3);
            arrow.enabled = edge;
            if (edge)
            {
                var way = v.z < 0 ? new Vector2(Mathf.Sign(pos.x), 0) : pos.normalized;
                float ang = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 45);
                arrow.rectTransform.anchoredPosition = way * 17;
            }

            int metres = Mathf.RoundToInt(flat.magnitude);
            if (metres != shownMetres || what != shownWhat)
            {
                shownMetres = metres; shownWhat = what;
                label.text = $"<b>{what}</b>  <color=#cbd5e1>{metres}m</color>";
                label.ForceMeshUpdate();
                back.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 18, 22);
            }
            // Near the bottom edge the words go above the marker, so they stay on screen
            float below = pos.y < bottom + 30 ? 26 : -26;
            // At the side edges the words slide inwards, so none of them are cut off
            float labelHalf = back.rectTransform.sizeDelta.x / 2, room = size.x / 2 - 10;
            float slide = Mathf.Clamp(0, -room + labelHalf - pos.x, room - labelHalf - pos.x);
            label.rectTransform.anchoredPosition = back.rectTransform.anchoredPosition = new Vector2(slide, below);
        }
    }
}
