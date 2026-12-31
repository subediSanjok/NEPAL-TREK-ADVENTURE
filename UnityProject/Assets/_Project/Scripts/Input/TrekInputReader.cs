using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NepalTrek.Input
{
    /// <summary>
    /// Cross-platform input abstraction supporting Unity's New Input System, Legacy Input Manager,
    /// and programmatic mobile virtual controls (Stage 7).
    /// </summary>
    public class TrekInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public float ZoomInput { get; private set; }
        public bool IsSprintHeld { get; private set; }
        public bool IsWalkTogglePressed { get; private set; }
        public bool JumpPressedThisFrame { get; private set; }
        public bool InteractPressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }
        public bool CursorTogglePressedThisFrame { get; private set; }
        public bool InventoryPressedThisFrame { get; private set; }
        public bool CampPressedThisFrame { get; private set; }
        public bool PolesTogglePressedThisFrame { get; private set; }
        public bool PhotoPressedThisFrame { get; private set; }
        public bool WeatherCyclePressedThisFrame { get; private set; }
        public bool PushToTalkHeld { get; private set; }
        public int QuickSlotPressed { get; private set; } // 1..4 or 0 if none

        // Hooks for Mobile Virtual Controls (Stage 7)
        private Vector2 _virtualMove;
        private Vector2 _virtualLook;
        private bool _virtualSprint;
        private bool _virtualJumpQueued;

        public void SetVirtualMove(Vector2 move) => _virtualMove = Vector2.ClampMagnitude(move, 1f);
        public void SetVirtualLook(Vector2 delta) => _virtualLook = delta;
        public void SetVirtualSprint(bool held) => _virtualSprint = held;
        public void QueueVirtualJump() => _virtualJumpQueued = true;

        private void Update()
        {
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;
            float zoom = 0f;
            bool sprint = false;
            bool walkToggle = false;
            bool jump = false;
            bool interact = false;
            bool pause = false;
            bool cursorToggle = false;
            bool inventory = false;
            bool camp = false;
            bool poles = false;
            bool photo = false;
            bool weatherCycle = false;
            bool ptt = false;
            int quickSlot = 0;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                        - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                        - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                move = new Vector2(x, y);

                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                walkToggle = kb.leftAltKey.wasPressedThisFrame || kb.capsLockKey.wasPressedThisFrame;
                jump = kb.spaceKey.wasPressedThisFrame;
                interact = kb.eKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame;
                cursorToggle = kb.tabKey.wasPressedThisFrame;
                inventory = kb.iKey.wasPressedThisFrame;
                camp = kb.cKey.wasPressedThisFrame;
                poles = kb.pKey.wasPressedThisFrame;
                photo = kb.fKey.wasPressedThisFrame;
                weatherCycle = kb.gKey.wasPressedThisFrame;
                ptt = kb.vKey.isPressed;
                if (kb.digit1Key.wasPressedThisFrame) quickSlot = 1;
                else if (kb.digit2Key.wasPressedThisFrame) quickSlot = 2;
                else if (kb.digit3Key.wasPressedThisFrame) quickSlot = 3;
                else if (kb.digit4Key.wasPressedThisFrame) quickSlot = 4;
            }

            if (mouse != null)
            {
                bool lookActive = Cursor.lockState == CursorLockMode.Locked || mouse.rightButton.isPressed;
                if (lookActive)
                {
                    look = mouse.delta.ReadValue();
                }
                zoom = mouse.scroll.ReadValue().y * 0.01f;
            }

            if (pad != null)
            {
                Vector2 stickL = pad.leftStick.ReadValue();
                if (stickL.sqrMagnitude > 0.04f) move = stickL;
                Vector2 stickR = pad.rightStick.ReadValue();
                if (stickR.sqrMagnitude > 0.04f) look += stickR * 12f;
                sprint |= pad.leftStickButton.isPressed || pad.rightShoulder.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                interact |= pad.buttonWest.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
            }
#else
            move = new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"), UnityEngine.Input.GetAxisRaw("Vertical"));
            bool lookActive = Cursor.lockState == CursorLockMode.Locked || UnityEngine.Input.GetMouseButton(1);
            if (lookActive)
            {
                look = new Vector2(UnityEngine.Input.GetAxis("Mouse X"), UnityEngine.Input.GetAxis("Mouse Y")) * 12f;
            }
            zoom = UnityEngine.Input.GetAxis("Mouse ScrollWheel") * 10f;
            sprint = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            walkToggle = UnityEngine.Input.GetKeyDown(KeyCode.LeftAlt);
            jump = UnityEngine.Input.GetKeyDown(KeyCode.Space);
            interact = UnityEngine.Input.GetKeyDown(KeyCode.E);
            pause = UnityEngine.Input.GetKeyDown(KeyCode.Escape);
            cursorToggle = UnityEngine.Input.GetKeyDown(KeyCode.Tab);
            inventory = UnityEngine.Input.GetKeyDown(KeyCode.I);
            camp = UnityEngine.Input.GetKeyDown(KeyCode.C);
            poles = UnityEngine.Input.GetKeyDown(KeyCode.P);
            photo = UnityEngine.Input.GetKeyDown(KeyCode.F);
            weatherCycle = UnityEngine.Input.GetKeyDown(KeyCode.G);
            ptt = UnityEngine.Input.GetKey(KeyCode.V);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) quickSlot = 1;
            else if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) quickSlot = 2;
            else if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) quickSlot = 3;
            else if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha4)) quickSlot = 4;
#endif

            if (_virtualMove.sqrMagnitude > 0.01f) move = _virtualMove;
            if (_virtualLook.sqrMagnitude > 0.001f) look += _virtualLook;
            sprint |= _virtualSprint;
            jump |= _virtualJumpQueued;
            _virtualJumpQueued = false;

            MoveInput = Vector2.ClampMagnitude(move, 1f);
            LookInput = look;
            ZoomInput = zoom;
            IsSprintHeld = sprint;
            IsWalkTogglePressed = walkToggle;
            JumpPressedThisFrame = jump;
            InteractPressedThisFrame = interact;
            PausePressedThisFrame = pause;
            CursorTogglePressedThisFrame = cursorToggle;
            InventoryPressedThisFrame = inventory;
            CampPressedThisFrame = camp;
            PolesTogglePressedThisFrame = poles;
            PhotoPressedThisFrame = photo;
            WeatherCyclePressedThisFrame = weatherCycle;
            PushToTalkHeld = ptt;
            QuickSlotPressed = quickSlot;
        }
    }
}
