using System;
using InkBlade.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using GroundPoint = System.Numerics.Vector2;

namespace InkBlade
{
    [RequireComponent(typeof(SortingGroup))]
    public sealed class PracticeMovement : MonoBehaviour
    {
        private const float RunFramesPerSecond = 8f;
        private const float RunStepDuration = 0.36f;
        private const float RunContactDuration = 0.11f;
        private const float RunPushStart = 0.26f;

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string moveActionId;
        [SerializeField] private string jumpActionId;
        [SerializeField] private string dodgeActionId;
        [SerializeField] private Vector2 minimum = new Vector2(-5.52f, -2.90f);
        [SerializeField] private Vector2 maximum = new Vector2(5.52f, -1.70f);
        [SerializeField, Min(0f)] private float moveSpeed = 2.6f;
        [SerializeField, Min(0.01f)] private float jumpHeight = 2f;
        [SerializeField] private bool spriteFacesLeft = true;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite runFirst;
        [SerializeField] private Sprite runSecond;
        [Tooltip("Turn off to use the original two-frame run at 8 frames per second.")]
        [SerializeField] private bool useSixFrameRun;
        [SerializeField] private Sprite[] runCycle;
        [SerializeField] private Sprite airbornePose;

        [Header("Dodge action")]
        [SerializeField] private Sprite dodgePose;
        [SerializeField, Min(6)] private int dodgeDurationFrames = 11;
        [SerializeField, Range(6, 8)] private int dodgeInvulnerableFrames = 7;
        [SerializeField, Min(0.01f)] private float dodgeDistance = 1.2f;

        private InputAction move;
        private InputAction jump;
        private InputAction dodge;
        private ArenaMovement movement;
        private ArenaJump jumpMotion;
        private ArenaDodge dodgeMotion;
        private PracticeAttack practiceAttack;
        private Transform bodyTransform;
        private Sprite idlePose;
        private Vector3 restScale;
        private Color restColor;
        private Color invulnerableColor;
        private float runTime;
        private bool jumpRequested;
        private GroundPoint? dodgeRequest;
        private int landingFramesLeft;
        private bool moving;

        public FighterActions Actions { get; } = new FighterActions();

        internal GroundPoint Feet => movement.Position;
        internal float Height => jumpMotion.Height + (practiceAttack != null ? practiceAttack.ReactionHeight : 0f);

        public float Stamina => dodgeMotion?.Stamina ?? ArenaDodge.MaxStamina;
        public bool IsDodgeInvulnerable => dodgeMotion != null && dodgeMotion.IsInvulnerable;

        private void Awake()
        {
            if (body == null || body.sprite == null || runFirst == null || runSecond == null || airbornePose == null || dodgePose == null)
            {
                Debug.LogError("Assign the body renderer and all practice poses.", this);
                enabled = false;
                return;
            }

            if (useSixFrameRun && (runCycle == null || runCycle.Length != 6 || Array.Exists(runCycle, frame => frame == null)))
            {
                Debug.LogError("Assign all six run sprites. Using the original run cycle.", this);
                useSixFrameRun = false;
            }

            Vector3 spawn = transform.position;
            movement = new ArenaMovement(new GroundPoint(spawn.x, spawn.y),
                new GroundPoint(minimum.x, minimum.y), new GroundPoint(maximum.x, maximum.y), moveSpeed);
            jumpMotion = new ArenaJump(jumpHeight);
            dodgeMotion = new ArenaDodge(dodgeDurationFrames, dodgeInvulnerableFrames, dodgeDistance);
            practiceAttack = GetComponent<PracticeAttack>();
            bodyTransform = body.transform;
            idlePose = body.sprite;
            restScale = bodyTransform.localScale;
            restColor = body.color;
            invulnerableColor = restColor;
            invulnerableColor.a *= 0.55f;
            ApplyPose(false);
        }

        private void OnEnable()
        {
            move = actions != null && !string.IsNullOrEmpty(moveActionId) ? actions.FindAction(moveActionId) : null;
            jump = actions != null && !string.IsNullOrEmpty(jumpActionId) ? actions.FindAction(jumpActionId) : null;
            dodge = actions != null && !string.IsNullOrEmpty(dodgeActionId) ? actions.FindAction(dodgeActionId) : null;
            if (move == null || jump == null || dodge == null)
            {
                Debug.LogError("Assign the practice Move, Jump and Dodge actions.", this);
                enabled = false;
                return;
            }

            jump.performed += RequestJump;
            dodge.performed += RequestDodge;
            move.Enable();
            jump.Enable();
            dodge.Enable();
        }

        private void RequestJump(InputAction.CallbackContext context)
        {
            if (!jumpMotion.IsAirborne)
            {
                jumpRequested = true;
            }
        }

        private void RequestDodge(InputAction.CallbackContext context)
        {
            Vector2 direction = move.ReadValue<Vector2>();
            if (!dodgeRequest.HasValue)
            {
                dodgeRequest = new GroundPoint(direction.x, direction.y);
            }
        }

        private void FixedUpdate()
        {
            if (practiceAttack != null) practiceAttack.AdvanceActions(Actions);
            else Actions.Advance();
            if (practiceAttack != null)
                movement.ApplyDisplacement(new GroundPoint(practiceAttack.AdvanceReaction(), 0f));

            if (Actions.IsLocomotion && practiceAttack != null && practiceAttack.TargetKnockedDown)
            {
                Actions.EndRound();
            }

            if (!Actions.IsLocomotion)
            {
                jumpRequested = false;
                if (!dodgeRequest.HasValue || !dodgeMotion.CanStartOnNextTick || practiceAttack == null ||
                    !practiceAttack.TryCancelIntoDodge())
                {
                    dodgeRequest = null;
                }
            }

            if (Actions.State == FighterAction.Hitstun || Actions.IsTerminal) dodgeMotion.Interrupt();
            GroundPoint displacement = dodgeMotion.Tick(dodgeRequest, movement.FacesLeft);
            if (dodgeMotion.Frame == 1 && dodgeRequest.HasValue)
            {
                movement.FaceHorizontally(dodgeRequest.Value.X);
                landingFramesLeft = 0;
            }

            dodgeRequest = null;
            movement.ApplyDisplacement(displacement);
            if (landingFramesLeft > 0)
            {
                landingFramesLeft--;
            }

            if (jumpRequested)
            {
                jumpRequested = false;
                jumpMotion.TryStart();
                landingFramesLeft = 0;
            }

            if (jumpMotion.Tick())
            {
                landingFramesLeft = dodgeMotion.IsDodging ? 0 : ArenaJump.LandingFrames;
            }

            int landingFrame = landingFramesLeft > 0 ? ArenaJump.LandingFrames - landingFramesLeft + 1 : 0;
            Actions.SyncLocomotion(moving, jumpMotion.Frame, dodgeMotion.Frame, landingFrame);
            if (practiceAttack != null)
            {
                practiceAttack.Tick(movement, Height);
            }

            GroundPoint previous = movement.Position;
            bool charging = Actions.State == FighterAction.Charging;
            if (!dodgeMotion.IsDodging && (Actions.IsLocomotion || charging))
            {
                Vector2 direction = move.ReadValue<Vector2>();
                float speedScale = charging ? (practiceAttack?.ChargeMoveScale ?? 0.5f) : 1f;
                movement.Step(new GroundPoint(direction.x, direction.y), Time.fixedDeltaTime * speedScale);
            }

            moving = movement.Position != previous;
            Actions.SyncLocomotion(moving, jumpMotion.Frame, dodgeMotion.Frame, landingFrame);
            if (practiceAttack != null) practiceAttack.TickEffects(movement.FacesLeft);
        }

        internal Vector2 BodyOffsetInWorld(Vector2 offset) => bodyTransform.TransformVector(offset);

        private void Update()
        {
            ApplyPose(moving);
        }

        private void OnDisable()
        {
            if (jump != null)
            {
                jump.performed -= RequestJump;
                jump.Disable();
            }

            if (dodge != null)
            {
                dodge.performed -= RequestDodge;
                dodge.Disable();
            }

            move?.Disable();
            jump = null;
            dodge = null;
            move = null;
            jumpRequested = false;
            dodgeRequest = null;
        }

        private void ApplyPose(bool moving)
        {
            GroundPoint ground = movement.Position;
            transform.position = new Vector3(ground.X, ground.Y, transform.position.z);
            bodyTransform.localPosition = Vector3.up * Height;
            body.flipX = movement.FacesLeft != spriteFacesLeft;

            body.color = IsDodgeInvulnerable ? invulnerableColor : restColor;
            if (practiceAttack != null && Actions.State == FighterAction.Hitstun)
                body.color *= new Color(1f, 0.68f, 0.59f, 1f);
            float compression = dodgeMotion.IsDodging ? 0f : 0.14f * landingFramesLeft / ArenaJump.LandingFrames;
            bodyTransform.localScale = Vector3.Scale(restScale, new Vector3(1f + 0.7f * compression, 1f - compression, 1f));

            bool attackFacesLeft = false;
            Sprite actionPose = practiceAttack != null ? practiceAttack.GetPose(out attackFacesLeft) : null;
            if (actionPose != null)
            {
                runTime = 0f;
                body.sprite = actionPose;
                body.flipX = movement.FacesLeft != attackFacesLeft;
            }
            else if (dodgeMotion.IsDodging)
            {
                runTime = 0f;
                body.sprite = dodgePose;
            }
            else if (jumpMotion.IsAirborne)
            {
                runTime = 0f;
                body.sprite = airbornePose;
            }
            else if (landingFramesLeft != 0 || !moving)
            {
                runTime = 0f;
                body.sprite = idlePose;
            }
            else if (useSixFrameRun)
            {
                bool secondStep = runTime >= RunStepDuration;
                float stepTime = secondStep ? runTime - RunStepDuration : runTime;
                int stepFrame = stepTime < RunContactDuration ? 0 : stepTime < RunPushStart ? 1 : 2;
                body.sprite = runCycle[(secondStep ? 3 : 0) + stepFrame];
                runTime = (runTime + Time.deltaTime) % (2f * RunStepDuration);
            }
            else
            {
                body.sprite = (int)(runTime * RunFramesPerSecond) % 2 == 0 ? runFirst : runSecond;
                runTime = (runTime + Time.deltaTime) % (2f / RunFramesPerSecond);
            }
        }
    }
}
