using InkBlade.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace InkBlade
{
    [RequireComponent(typeof(Camera))]
    public sealed class PracticeViewport : MonoBehaviour
    {
        private const float ReferenceWidth = 1280f;
        private const float ReferenceHeight = 720f;
        private const float ReferenceAspect = ReferenceWidth / ReferenceHeight;
        private static readonly Rect MoveHint = new Rect(24f, 24f, 872f, 42f);
        private static readonly Rect StaminaTrack = new Rect(24f, 74f, 184f, 28f);

        private static readonly Rect TargetTrack = new Rect(1016f, 24f, 240f, 28f);
        private static readonly Rect EquippedWeapon = new Rect(24f, 190f, 292f, 30f);
        private static readonly Rect PlayerAction = new Rect(24f, 110f, 292f, 34f);
        private static readonly Rect ChargeTrack = new Rect(24f, 152f, 292f, 28f);
        private static readonly Rect PlayerHealth = new Rect(222f, 74f, 220f, 28f);
        private static readonly Rect PlayerEnergy = new Rect(458f, 74f, 192f, 28f);
        private static readonly Rect PlayerDefense = new Rect(666f, 74f, 240f, 28f);
        private static readonly Rect DebugLegend = new Rect(24f, 658f, 540f, 32f);
        private static readonly Rect TargetEnergy = new Rect(1016f, 102f, 240f, 28f);
        private static readonly Rect TargetDefense = new Rect(856f, 180f, 400f, 30f);
        private static readonly Rect TargetDown = new Rect(1016f, 138f, 240f, 34f);
        private static readonly Rect HitFeedback = new Rect(1016f, 60f, 240f, 34f);

        [SerializeField] private PracticeMovement player;
        [SerializeField] private PracticeTarget target;
        [SerializeField] private bool showActionState;
        [SerializeField] private bool showCombatBoxes;

        private PracticeAttack playerAttack;
        private Camera arenaCamera;
        private GUIStyle hintStyle;

        private void Awake()
        {
            arenaCamera = GetComponent<Camera>();
            if (player != null) playerAttack = player.GetComponent<PracticeAttack>();
            arenaCamera.aspect = ReferenceAspect;
            arenaCamera.transparencySortMode = TransparencySortMode.CustomAxis;
            arenaCamera.transparencySortAxis = Vector3.up;
            FitWindow();
        }

        private void LateUpdate()
        {
            FitWindow();
        }

        private void FitWindow()
        {
            if (Screen.width == 0 || Screen.height == 0)
            {
                return;
            }

            float aspect = (float)Screen.width / Screen.height;
            float width = Mathf.Min(1f, ReferenceAspect / aspect);
            float height = Mathf.Min(1f, aspect / ReferenceAspect);
            arenaCamera.rect = new Rect((1f - width) / 2f, (1f - height) / 2f, width, height);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 19,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color32(239, 237, 220, 255) }
                };
            }

            Rect viewport = arenaCamera.pixelRect;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            float scale = viewport.width / ReferenceWidth;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(viewport.xMin, Screen.height - viewport.yMax, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
            if (showCombatBoxes) DrawCombatBoxes(viewport, scale);
            GUI.color = new Color32(12, 25, 32, 235);
            GUI.DrawTexture(MoveHint, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(MoveHint, "WASD Move  /  Space Jump  /  Shift Dodge  /  LMB Attack or Charge  /  G Parry", hintStyle);

            if (player != null)
            {
                DrawStamina();
                DrawPlayerDefense();
                if (showActionState)
                {
                    FighterActions actions = player.Actions;
                    string state = actions.State.ToString();
                    if (actions.State == FighterAction.GroundNormal && playerAttack?.InputState != null)
                        state += $" {playerAttack.InputState.Stage}";
                    DrawStatus(PlayerAction, $"{state}  {actions.Phase}  {actions.Frame}", new Color32(12, 25, 32, 235));
                }

                DrawCombatInput();
                if (showActionState && playerAttack?.InputState != null)
                    DrawStatus(EquippedWeapon, playerAttack.WeaponName, new Color32(12, 25, 32, 235));
            }

            if (target != null && target.State != null)
            {
                DrawTarget();
            }

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        private void DrawCombatInput()
        {
            WeaponInput input = playerAttack?.InputState;
            if (input == null) return;
            if (player.Actions.State == FighterAction.Charging)
            {
                float fill = Mathf.Clamp01((float)input.HeldFrames / input.Profile.ChargeThreshold(3));
                DrawGauge(ChargeTrack, fill, $"Charge {input.ChargeLevel} / 3", new Color32(46, 109, 143, 235));
            }
            else if (player.Actions.State == FighterAction.ChargeRelease)
            {
                DrawStatus(ChargeTrack, $"Charge release {input.ReleasedChargeLevel}", new Color32(36, 79, 110, 235));
            }
            else if (input.ComboFramesLeft > 0 && showActionState)
            {
                DrawStatus(ChargeTrack, $"Combo window {input.ComboFramesLeft}", new Color32(12, 25, 32, 235));
            }
        }

        private void DrawStamina()
        {
            const float maximum = Combat.ArenaDodge.MaxStamina;
            float stamina = player.Stamina;
            DrawGauge(StaminaTrack, stamina / maximum, $"Stamina {Mathf.FloorToInt(stamina)} / {maximum:0}",
                new Color32(151, 102, 30, 235));
        }

        private void DrawTarget()
        {
            TrainingTarget health = target.State;
            DrawGauge(TargetTrack, health.Health / health.MaxHealth, $"Target HP  {health.Health:0.##} / {health.MaxHealth}",
                new Color32(143, 53, 46, 235));

            DrawEnergy(TargetEnergy, health.Energy);
            if (health.Actions.State == FighterAction.Knockdown)
            {
                DrawStatus(TargetDown, "TARGET DOWN", new Color32(12, 25, 32, 235));
            }

            string feedback = ContactLabel(target.RecentContact, target.LastDamage);
            if (feedback.Length == 0 && target.RecentOutcome == ArenaNormalAttack.Outcome.Miss) feedback = "MISS";
            if (feedback.Length > 0)
                DrawStatus(HitFeedback, feedback, new Color32(76, 43, 39, 240));

            if (showActionState || showCombatBoxes)
            {
                FighterActions state = health.Actions;
                DrawStatus(TargetDefense, $"{target.Mode}  {state.State} {state.Frame}  Armor {health.ArmorLayers}",
                    new Color32(12, 25, 32, 235));
            }
        }

        private void DrawPlayerDefense()
        {
            TrainingTarget health = playerAttack?.Defense;
            if (health == null) return;

            DrawGauge(PlayerHealth, health.Health / health.MaxHealth, $"HP {health.Health:0.##} / {health.MaxHealth}",
                new Color32(143, 53, 46, 235));
            DrawEnergy(PlayerEnergy, health.Energy);
            var contact = playerAttack.RecentDefense;
            string label = ContactLabel(contact.Kind, contact.Damage);
            if (label.Length > 0)
                DrawStatus(PlayerDefense, label, new Color32(37, 73, 92, 240));
            else if (health.ArmorLayers > 0)
                DrawStatus(PlayerDefense, $"Armor {health.ArmorLayers}", new Color32(37, 73, 92, 240));
        }

        private static string ContactLabel(ContactKind kind, float damage)
        {
            switch (kind)
            {
                case ContactKind.Hit: return $"HIT   -{damage:0.##}";
                case ContactKind.Armored: return $"ARMOR   -{damage:0.##}";
                case ContactKind.Evaded: return "DODGED";
                case ContactKind.Parried: return "PARRIED";
                default: return string.Empty;
            }
        }

        private void DrawCombatBoxes(Rect viewport, float scale)
        {
            if (scale <= 0f) return;

            Color hurt = new Color32(82, 222, 201, 235);
            Color strike = new Color32(255, 156, 71, 245);
            Color swordQi = new Color32(202, 143, 255, 245);
            if (playerAttack?.Defense != null)
            {
                DrawBox(playerAttack.Hurtbox, hurt, viewport, scale);
                DrawBox(playerAttack.AttackBox, strike, viewport, scale);
                DrawBox(playerAttack.SwordQiBox, swordQi, viewport, scale);
            }

            if (target != null && target.State != null && target.isActiveAndEnabled)
            {
                DrawBox(target.Hurtbox, hurt, viewport, scale);
                DrawBox(target.AttackBox, strike, viewport, scale);
            }

            DrawStatus(DebugLegend, "Cyan  Hurtbox   /   Orange  Active strike   /   Purple  Sword qi",
                new Color32(12, 25, 32, 235));
        }

        private void DrawBox(CombatBox? candidate, Color color, Rect viewport, float scale)
        {
            if (!candidate.HasValue) return;
            CombatBox box = candidate.Value;
            Vector3 groundNear = arenaCamera.WorldToScreenPoint(new Vector3(box.Minimum.X, box.Minimum.Y, 0f));
            Vector3 groundFar = arenaCamera.WorldToScreenPoint(new Vector3(box.Maximum.X, box.Maximum.Y, 0f));
            Vector3 bottom = arenaCamera.WorldToScreenPoint(new Vector3(box.Minimum.X, box.Minimum.Y + box.Bottom, 0f));
            Vector3 top = arenaCamera.WorldToScreenPoint(new Vector3(box.Maximum.X, box.Maximum.Y + box.Top, 0f));
            float left = (groundNear.x - viewport.xMin) / scale;
            float width = Mathf.Max(2f, (groundFar.x - groundNear.x) / scale);
            DrawOutline(new Rect(left, (viewport.yMax - groundFar.y) / scale, width,
                Mathf.Max(2f, (groundFar.y - groundNear.y) / scale)), color);
            color.a *= 0.7f;
            DrawOutline(new Rect(left, (viewport.yMax - top.y) / scale, width,
                Mathf.Max(2f, (top.y - bottom.y) / scale)), color);
        }

        private static void DrawOutline(Rect rect, Color color)
        {
            GUI.color = color;
            var pixel = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, rect.width, 2f), pixel);
            GUI.DrawTexture(new Rect(rect.xMin, rect.yMax - 2f, rect.width, 2f), pixel);
            GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, 2f, rect.height), pixel);
            GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.yMin, 2f, rect.height), pixel);
        }

        private void DrawStatus(Rect bounds, string label, Color background)
        {
            GUI.color = background;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(bounds, label, hintStyle);
        }

        private void DrawEnergy(Rect track, float energy)
        {
            const int maximum = TrainingTarget.MaxEnergy;
            DrawGauge(track, energy / maximum, $"Energy {Mathf.FloorToInt(energy)} / {maximum}",
                new Color32(61, 104, 158, 235));
        }

        private void DrawGauge(Rect track, float ratio, string label, Color fillColor)
        {
            GUI.color = new Color32(12, 25, 32, 235);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            Rect fill = track;
            fill.width *= ratio;
            GUI.color = fillColor;
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(track, label, hintStyle);
        }
    }
}
