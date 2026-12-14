using System.Collections.Generic;
using InkBlade.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace InkBlade
{
    public sealed class PracticeLongswordEffects : MonoBehaviour
    {
        private const int SweepSamples = 15;
        private static readonly Color PaleBlue = new Color(0.82f, 0.98f, 1f);
        private static readonly Color IceBlue = new Color(0.31f, 0.76f, 1f);
        private static readonly Color ClearBlue = new Color(0.22f, 0.56f, 0.97f, 0f);

        // Sword anchors and sweep shapes come from the approved longsword preview.
        private static readonly Sweep[] GroundSweeps =
        {
            new Sweep(7, 280, 331, 78, 333, 1.22f, 1f, 9f / 75f, 0.35f),
            new Sweep(7, 345, 294, 165, 239, 1.19f, -1f, 9f / 75f, 0.49f),
            new Sweep(10, 383, 381, 155, 487, 1.71f, 1f, 13f / 75f, 0.88f),
        };
        private static readonly Vector2 ChargeGuard = FromCanvas(497, 364);
        private static readonly Vector2 ChargeTip = FromCanvas(318, 266);
        private static readonly float[] BeamHeight = { 0.37f, 0.56f, 0.86f };

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite swordQi;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private Mesh bladeMesh;
        private MeshRenderer bladeLight;
        private SpriteRenderer flyingSwordQi;

        private void Awake()
        {
            if (body == null || swordQi == null)
            {
                Debug.LogError("Assign the longsword body renderer and sword qi sprite.", this);
                enabled = false;
                return;
            }

            var lightObject = new GameObject("Longsword Blade Light");
            lightObject.transform.SetParent(body.transform, false);
            bladeMesh = new Mesh { name = "Longsword Blade Light" };
            bladeMesh.MarkDynamic();
            lightObject.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
            bladeLight = lightObject.AddComponent<MeshRenderer>();
            bladeLight.sharedMaterial = body.sharedMaterial;
            bladeLight.sortingLayerID = body.sortingLayerID;
            bladeLight.sortingOrder = body.sortingOrder + 1;
            bladeLight.shadowCastingMode = ShadowCastingMode.Off;
            bladeLight.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", Texture2D.whiteTexture);
            bladeLight.SetPropertyBlock(properties);

            // A world-space renderer keeps the released sword qi independent of the fighter.
            flyingSwordQi = new GameObject("Longsword Sword Qi").AddComponent<SpriteRenderer>();
            flyingSwordQi.sprite = swordQi;
            SortingGroup sorting = GetComponent<SortingGroup>();
            flyingSwordQi.sortingLayerID = sorting.sortingLayerID;
            flyingSwordQi.sortingOrder = sorting.sortingOrder + 1;
            Hide();
        }

        internal void Tick(FighterActions fighter, WeaponInput input, LongswordSwordQi flight, bool facesLeft)
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();

            if (fighter.State == FighterAction.GroundNormal)
            {
                DrawSweep(input.Stage, fighter.Frame, input.Profile.NormalTiming(input.Stage));
            }
            else if (fighter.State == FighterAction.Charging)
            {
                DrawCharge(input.HeldFrames, input.ChargeLevel, input.Profile);
            }

            bladeLight.enabled = vertices.Count != 0;
            if (bladeLight.enabled)
            {
                bladeLight.transform.localScale = new Vector3(facesLeft ? 1f : -1f, 1f, 1f);
                bladeMesh.Clear();
                bladeMesh.SetVertices(vertices);
                bladeMesh.SetColors(colors);
                bladeMesh.SetTriangles(triangles, 0);
            }

            DrawSwordQi(flight);
        }

        private void DrawSweep(int stage, int frame, ActionTiming timing)
        {
            const int ticksPerPose = ArenaNormalAttack.TicksPerGroundPose;
            if (stage > GroundSweeps.Length) return;
            float poseTime = (frame - 1f) / ticksPerPose;
            float startup = (float)timing.Startup / ticksPerPose;
            float tailEnd = (float)timing.LastActiveFrame / ticksPerPose + 5f;
            if (poseTime < startup || poseTime >= tailEnd) return;

            Sweep sweep = GroundSweeps[stage - 1];
            ActionTiming original = LongswordInput.TimingForStage(stage);
            float originalStartup = original.Startup / (float)ticksPerPose;
            float originalEnd = original.LastActiveFrame / (float)ticksPerPose;
            float strikePeak = Mathf.Lerp(startup, tailEnd - 5f, Mathf.InverseLerp(originalStartup, originalEnd, sweep.Peak));
            float progress = Mathf.Clamp01((poseTime - startup) / Mathf.Max(0.1f, strikePeak - startup));
            float fade = Mathf.Clamp01((tailEnd - poseTime) / Mathf.Max(0.1f, tailEnd - strikePeak));
            float front = -sweep.Span * (1f - progress);
            float back = front - (0.24f + 0.76f * progress) * sweep.Span * fade;
            Color edge = WithAlpha(PaleBlue, fade * (0.62f + 0.32f * progress));
            Color blade = WithAlpha(IceBlue, 0.72f * edge.a);

            Vector2 lastOuter = sweep.Point(back * sweep.Direction, 0f);
            Vector2 lastBlade = lastOuter;
            Vector2 lastInner = lastOuter;
            for (int i = 1; i < SweepSamples; i++)
            {
                float fraction = (float)i / (SweepSamples - 1);
                float angle = Mathf.Lerp(back, front, fraction) * sweep.Direction;
                float thickness = sweep.Thickness * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * fraction)), 0.72f) * fade;
                Vector2 outer = sweep.Point(angle, 0f);
                Vector2 mid = sweep.Point(angle, -0.33f * thickness);
                Vector2 inner = sweep.Point(angle, -thickness);
                AddQuad(lastOuter, outer, mid, lastBlade, edge, blade);
                AddQuad(lastBlade, mid, inner, lastInner, blade, ClearBlue);
                lastOuter = outer;
                lastBlade = mid;
                lastInner = inner;
            }
        }

        private void DrawCharge(int heldFrames, int level, WeaponInputProfile profile)
        {
            float pulse = 0.88f + 0.12f * Mathf.Sin(heldFrames * 0.34f);
            float width = (2.8f + level * 1.4f) / 75f;
            AddLine(ChargeGuard, ChargeTip, 3f * width, WithAlpha(IceBlue, 0.13f * pulse));
            AddLine(ChargeGuard, ChargeTip, width, WithAlpha(IceBlue, 0.62f * pulse));
            AddLine(ChargeGuard, ChargeTip, 0.32f * width, WithAlpha(PaleBlue, 0.88f * pulse));

            for (int i = 0; i < 7 + 3 * level; i++)
            {
                float cycle = (i * 0.178f + heldFrames * 0.031f) % 1f;
                float along = 0.12f + 0.75f * ((i * 0.324f) % 1f);
                float angle = heldFrames * 0.065f + i * 2.4f;
                float radius = (1f - cycle) * (17f + 4f * level) / 75f;
                Vector2 at = Vector2.Lerp(ChargeGuard, ChargeTip, along) +
                    radius * new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                float size = (1.2f + cycle) / 75f;
                Color sparkle = WithAlpha(PaleBlue, 0.22f + 0.54f * cycle);
                AddQuad(at + Vector2.up * size, at + Vector2.right * size,
                    at - Vector2.up * size, at - Vector2.right * size, sparkle, sparkle);
            }

            if (level == 0) return;
            int tierStart = profile.ChargeThreshold(level);
            float growth = (heldFrames - tierStart) / 7f;
            if (growth >= 1f) return;
            float ringRadius = (5f + 21f * growth) / 75f;
            Color ring = WithAlpha(IceBlue, 0.80f * (1f - growth));
            const int sides = 24;
            Vector2 last = ChargeTip + Vector2.right * ringRadius;
            for (int i = 1; i <= sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                Vector2 next = ChargeTip + ringRadius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                AddLine(last, next, 1.4f / 75f, ring);
                last = next;
            }
        }

        private void DrawSwordQi(LongswordSwordQi flight)
        {
            if (!flight.IsFlying)
            {
                flyingSwordQi.enabled = false;
                return;
            }

            float progress = flight.Progress;
            var tip = flight.Tip;
            flyingSwordQi.flipX = !flight.FacesLeft;
            flyingSwordQi.transform.position = new Vector3(tip.X, tip.Y, transform.position.z);
            float height = BeamHeight[flight.Tier - 1] * (0.73f + 0.22f * Mathf.Sin(Mathf.PI * progress));
            float scale = height * swordQi.pixelsPerUnit / swordQi.rect.height;
            float extension = 0.43f + 0.48f * Mathf.Clamp01(progress * 1.8f);
            flyingSwordQi.transform.localScale = new Vector3(scale * extension, scale, 1f);
            float remaining = 1f - (float)flight.Age / flight.Duration;
            flyingSwordQi.color = WithAlpha(Color.white, Mathf.Clamp01(remaining * 3f));
            flyingSwordQi.enabled = true;
        }

        private void AddLine(Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 across = Vector2.Perpendicular(end - start).normalized * (0.5f * width);
            AddQuad(start - across, end - across, end + across, start + across, color, color);
        }

        private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color outer, Color inner)
        {
            int first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            colors.Add(outer);
            colors.Add(outer);
            colors.Add(inner);
            colors.Add(inner);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Vector2 FromCanvas(float x, float y) => new Vector2((x - 410f) / 193f, (650f - y) / 193f);

        internal void Hide()
        {
            if (bladeLight != null) bladeLight.enabled = false;
            if (flyingSwordQi != null) flyingSwordQi.enabled = false;
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (bladeLight != null) Destroy(bladeLight.gameObject);
            if (bladeMesh != null) Destroy(bladeMesh);
            if (flyingSwordQi != null) Destroy(flyingSwordQi.gameObject);
        }

        private readonly struct Sweep
        {
            internal readonly int Peak;
            internal readonly float Span, Direction, Thickness;
            private readonly Vector2 guard, axis, across;
            private readonly float radius;

            internal Sweep(int peak, float guardX, float guardY, float tipX, float tipY,
                float span, float direction, float thickness, float depth)
            {
                Peak = peak;
                Span = span;
                Direction = direction;
                Thickness = thickness;
                guard = FromCanvas(guardX, guardY);
                Vector2 blade = FromCanvas(tipX, tipY) - guard;
                radius = blade.magnitude + 3f / 75f;
                axis = blade.normalized;
                across = -Vector2.Perpendicular(axis) * depth;
            }

            internal Vector2 Point(float angle, float offset) =>
                guard + (radius + offset) * (axis * Mathf.Cos(angle) + across * Mathf.Sin(angle));
        }
    }
}
