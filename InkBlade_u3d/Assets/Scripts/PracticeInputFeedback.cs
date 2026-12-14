using UnityEngine;
using UnityEngine.InputSystem;

namespace InkBlade
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PracticeInputFeedback : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField, Tooltip("ID of the Move action in the input asset.")]
        private string moveActionId;
        [SerializeField] private Color pressedColor = new Color(0.85f, 0.94f, 0.74f);

        private SpriteRenderer marker;
        private InputAction move;
        private Color idleColor;

        private void Awake()
        {
            marker = GetComponent<SpriteRenderer>();
            idleColor = marker.color;
        }

        private void OnEnable()
        {
            if (actions != null && !string.IsNullOrEmpty(moveActionId))
            {
                move = actions.FindAction(moveActionId);
            }

            if (move == null)
            {
                Debug.LogError("Assign an input asset and a valid Move action ID.", this);
                enabled = false;
                return;
            }

            move.Enable();
        }

        private void FixedUpdate()
        {
            marker.color = move.ReadValue<Vector2>() == Vector2.zero ? idleColor : pressedColor;
        }

        private void OnDisable()
        {
            move?.Disable();
            move = null;
            marker.color = idleColor;
        }
    }
}
