using UnityEngine;
using UnityEngine.InputSystem;

namespace IFBattle
{
    /// <summary>
    /// Le as teclas de um jogador no MESMO teclado usando o novo Input System.
    /// Os ataques/dash tem buffer curto para o comando nao se perder entre frames.
    /// </summary>
    public class FighterInput : MonoBehaviour
    {
        [Header("Teclas")]
        public Key left = Key.A;
        public Key right = Key.D;
        public Key up = Key.W;
        public Key down = Key.S;
        public Key punch = Key.Z;
        public Key kick = Key.X;
        public Key block = Key.C;
        public Key dash = Key.V;

        [Header("Buffer de comando")]
        [Min(0f)] public float bufferTime = 0.16f;

        public bool LeftHeld { get; private set; }
        public bool RightHeld { get; private set; }
        public bool UpHeld { get; private set; }
        public bool DownHeld { get; private set; }
        public bool BlockHeld { get; private set; }

        public int MoveX => (RightHeld ? 1 : 0) - (LeftHeld ? 1 : 0);
        public int MoveY => (UpHeld ? 1 : 0) - (DownHeld ? 1 : 0);

        float punchBuffer, kickBuffer, dashBuffer;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null)
            {
                LeftHeld = RightHeld = UpHeld = DownHeld = BlockHeld = false;
                return;
            }

            LeftHeld = IsHeld(kb, left);
            RightHeld = IsHeld(kb, right);
            UpHeld = IsHeld(kb, up);
            DownHeld = IsHeld(kb, down);
            BlockHeld = IsHeld(kb, block);

            if (WasPressed(kb, punch)) punchBuffer = bufferTime;
            if (WasPressed(kb, kick)) kickBuffer = bufferTime;
            if (WasPressed(kb, dash)) dashBuffer = bufferTime;

            float dt = Time.unscaledDeltaTime;
            punchBuffer = Mathf.Max(0f, punchBuffer - dt);
            kickBuffer = Mathf.Max(0f, kickBuffer - dt);
            dashBuffer = Mathf.Max(0f, dashBuffer - dt);
        }

        public bool ConsumePunch()
        {
            if (punchBuffer <= 0f) return false;
            punchBuffer = 0f;
            return true;
        }

        public bool ConsumeKick()
        {
            if (kickBuffer <= 0f) return false;
            kickBuffer = 0f;
            return true;
        }

        public bool ConsumeDash()
        {
            if (dashBuffer <= 0f) return false;
            dashBuffer = 0f;
            return true;
        }

        static bool IsHeld(Keyboard kb, Key key)
        {
            var control = kb[key];
            return control != null && control.isPressed;
        }

        static bool WasPressed(Keyboard kb, Key key)
        {
            var control = kb[key];
            return control != null && control.wasPressedThisFrame;
        }
    }
}
