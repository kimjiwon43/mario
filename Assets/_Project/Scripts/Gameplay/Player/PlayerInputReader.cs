using UnityEngine;
using UnityEngine.InputSystem;

namespace Mario.Gameplay.Player
{
    /// <summary>
    /// Input Actions 에셋(MarioControls)의 Player 맵을 읽어 IPlayerInput으로 전달한다. (FR-015)
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour, IPlayerInput
    {
        const string MapName = "Player";

        [SerializeField] InputActionAsset actions;

        InputActionMap map;
        InputAction move;
        InputAction jump;
        InputAction run;
        bool jumpPressed;

        public float MoveX => move != null ? Mathf.Clamp(move.ReadValue<Vector2>().x, -1f, 1f) : 0f;

        public bool RunHeld => run != null && run.IsPressed();

        public bool JumpHeld => jump != null && jump.IsPressed();

        public bool DownHeld => move != null && move.ReadValue<Vector2>().y < -0.5f;

        public bool ConsumeJumpPressed()
        {
            bool pressed = jumpPressed;
            jumpPressed = false;
            return pressed;
        }

        void OnEnable()
        {
            if (actions == null)
            {
                Debug.LogError($"{nameof(PlayerInputReader)}: Input Actions 에셋이 지정되지 않았습니다.", this);
                enabled = false;
                return;
            }

            map = actions.FindActionMap(MapName, throwIfNotFound: true);
            move = map.FindAction("Move", throwIfNotFound: true);
            jump = map.FindAction("Jump", throwIfNotFound: true);
            run = map.FindAction("Run", throwIfNotFound: true);

            jump.performed += OnJumpPerformed;
            map.Enable();
        }

        void OnDisable()
        {
            if (jump != null)
            {
                jump.performed -= OnJumpPerformed;
            }

            map?.Disable();
            jumpPressed = false;
        }

        void OnJumpPerformed(InputAction.CallbackContext context)
        {
            jumpPressed = true;
        }
    }
}
