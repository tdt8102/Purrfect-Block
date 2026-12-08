using UnityEngine;
using UnityEngine.InputSystem;

namespace PB.Presentation
{
    public struct PointerState
    {
        public bool Available;
        public Vector2 Position; // screen pixels
        public bool Pressed;      // held this frame
        public bool WentDown;
        public bool WentUp;
    }

    /// <summary>Touch and mouse behind one interface (ARCHITECTURE ADR-07).</summary>
    public interface IPointerSource
    {
        PointerState Poll();
    }

    public sealed class InputSystemPointerSource : IPointerSource
    {
        public PointerState Poll()
        {
            var p = Pointer.current;
            if (p == null) return default;
            return new PointerState
            {
                Available = true,
                Position = p.position.ReadValue(),
                Pressed = p.press.isPressed,
                WentDown = p.press.wasPressedThisFrame,
                WentUp = p.press.wasReleasedThisFrame
            };
        }
    }
}
