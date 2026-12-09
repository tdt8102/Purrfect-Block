using PB.Utils;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>
    /// Procedural squishy animation for one cat: springs + idle behaviours. Purely visual: it only moves child
    /// transforms around a fixed anchor and the root toward a target; the Domain never reads any of this.
    /// All values are initial tuning numbers (ANIMATION_GUIDE.md).
    /// </summary>
    public sealed class CatAnimationController
    {
        readonly CatView v;
        readonly CatExpressionController expr;
        readonly CatDeformationController deform;
        readonly Pcg32 rng;

        // root follow
        SpringFloat posX, posZ, scale;
        // pivot
        SpringFloat squash, lift, pitch, roll;
        // secondary
        SpringFloat headPitch, headRoll, earL, earR, tailYaw, tailPitch;
        SpringFloat jigX, jigY, jigZ;
        SpringFloat shadow;

        Quaternion headRest, earLRest, earRRest, tailRest;
        Vector3 shadowBaseScale;
        float restScale = 1f;
        Vector3 anchorWorld;
        float time, breathPeriod, breathPhase;
        float nextEar, nextTail, nextSleep;
        float prevVx, prevVz;
        bool settledSnap;
        float leaveAt;

        public CatMode Mode { get; private set; } = CatMode.Tray;
        /// <summary>True once a Leaving cat has shrunk away; the owner then returns the view to its pool.</summary>
        public bool Finished { get; private set; }
        public Vector3 RootTarget => new Vector3(posX.Target, 0f, posZ.Target);

        public CatAnimationController(CatView view, CatExpressionController expression, CatDeformationController deformation, Pcg32 cosmetic)
        {
            v = view; expr = expression; deform = deformation; rng = cosmetic;
            v.PivotRest = v.Pivot.localPosition;
            headRest = v.HeadPivot.localRotation; earLRest = v.EarL.localRotation; earRRest = v.EarR.localRotation; tailRest = v.TailPivot.localRotation;
            shadowBaseScale = v.ShadowRoot != null ? v.ShadowRoot.localScale : Vector3.one;
            breathPeriod = 2.5f + rng.NextInt(2000) / 1000f;
            breathPhase = rng.NextInt(6283) / 1000f;
            nextEar = 3f + rng.NextInt(6000) / 1000f;
            nextTail = 2f + rng.NextInt(4000) / 1000f;
            nextSleep = float.MaxValue;
            posX = new SpringFloat(0, 14f, 0.85f); posZ = new SpringFloat(0, 14f, 0.85f);
            scale = new SpringFloat(1, 9f, 0.7f);
            squash = new SpringFloat(0, 9f, 0.3f); lift = new SpringFloat(0, 8f, 0.6f);
            pitch = new SpringFloat(0, 10f, 0.5f); roll = new SpringFloat(0, 10f, 0.5f);
            headPitch = new SpringFloat(0, 8f, 0.35f); headRoll = new SpringFloat(0, 8f, 0.35f);
            earL = new SpringFloat(0, 9f, 0.3f); earR = new SpringFloat(0, 9f, 0.3f);
            tailYaw = new SpringFloat(0, 6f, 0.25f); tailPitch = new SpringFloat(0, 6f, 0.3f);
            jigX = new SpringFloat(0, 7f, 0.22f); jigY = new SpringFloat(0, 7f, 0.22f); jigZ = new SpringFloat(0, 7f, 0.22f);
            shadow = new SpringFloat(1, 10f, 0.8f);
        }

        /// <summary>Place the cat instantly (no animation) at a world position and uniform scale.</summary>
        public void Snap(Vector3 rootWorld, float uniformScale, CatMode mode)
        {
            Mode = mode; restScale = uniformScale; anchorWorld = rootWorld;
            posX.SnapTo(rootWorld.x); posZ.SnapTo(rootWorld.z); scale.SnapTo(uniformScale);
            squash.SnapTo(0); lift.SnapTo(0); pitch.SnapTo(0); roll.SnapTo(0);
            Apply();
        }

        public void SetTrayHome(Vector3 rootWorld, float uniformScale)
        {
            Mode = CatMode.Tray; restScale = uniformScale; anchorWorld = rootWorld;
            posX.Target = rootWorld.x; posZ.Target = rootWorld.z; scale.Target = uniformScale;
        }

        // ------------------------------------------------------------------ actions
        public void BeginDrag(float boardScale)
        {
            Mode = CatMode.Dragging; settledSnap = false;
            posX.Frequency = posZ.Frequency = 14f; posX.Damping = posZ.Damping = 0.85f;
            scale.Target = boardScale;
            lift.Target = 0.35f; squash.Value = 0f; squash.Target = 0.10f; squash.Frequency = 6f; squash.Damping = 0.6f;
            shadow.Target = 1.15f;
            expr.React(CatExpression.Surprised, 0.45f); expr.SetBase(CatExpression.Happy);
            tailYaw.Kick(260f); earL.Kick(300f); earR.Kick(-300f);
            nextSleep = float.MaxValue;
        }

        public void DragTo(Vector3 rootWorld) { posX.Target = rootWorld.x; posZ.Target = rootWorld.z; }

        public void DropOnBoard(Vector3 anchorWorldPos)
        {
            Mode = CatMode.Placed; settledSnap = false;
            anchorWorld = anchorWorldPos; restScale = 1f;
            posX.Target = anchorWorldPos.x; posZ.Target = anchorWorldPos.z; posX.Frequency = posZ.Frequency = 18f; posX.Damping = posZ.Damping = 0.9f;
            scale.Target = 1f;
            lift.Target = 0f;
            squash.Frequency = 9f; squash.Damping = 0.3f; squash.Target = 0f; squash.Value = -0.18f; squash.Velocity = 0f;
            shadow.Target = 1f;
            jigY.Kick(-1.2f);
            expr.SetBase(CatExpression.Relaxed); expr.React(CatExpression.Happy, 0.5f);
            nextSleep = time + 6f + rng.NextInt(6000) / 1000f;
        }

        /// <summary>A cleared fragment: hops happily, then shrinks away ("goes to sleep"). It is a pure visual actor, not part of the board.</summary>
        public void PlayCleared(float delay)
        {
            Mode = CatMode.Leaving; Finished = false; settledSnap = true;
            leaveAt = time + delay;
            lift.Frequency = 6f; lift.Damping = 0.3f; lift.Target = 0f; lift.Kick(14f);
            squash.Kick(-3f);
            expr.SetBase(CatExpression.Happy); expr.React(CatExpression.Excited, delay + 0.4f);
        }

        /// <summary>A surviving fragment looks up, surprised, then settles (ARCHITECTURE §7).</summary>
        public void Startle()
        {
            expr.React(CatExpression.Surprised, 0.7f); expr.SetBase(CatExpression.Relaxed);
            squash.Kick(-3f); jigY.Kick(-1.2f);
        }

        public void ReturnToTray()
        {
            Mode = CatMode.Returning; settledSnap = false;
            posX.Target = anchorWorld.x; posZ.Target = anchorWorld.z; posX.Frequency = posZ.Frequency = 9f; posX.Damping = posZ.Damping = 0.7f;
            scale.Target = restScale;
            lift.Target = 0f; squash.Target = 0f; squash.Frequency = 9f; squash.Damping = 0.3f;
            shadow.Target = 1f;
            roll.Frequency = 11f; roll.Damping = 0.15f; roll.Value = 8f * MotionSettings.Intensity; // reject shake
            expr.React(CatExpression.Confused, 0.8f);
        }

        // ------------------------------------------------------------------ tick
        public void Tick(float dt)
        {
            time += dt;
            float vx = posX.Velocity, vz = posZ.Velocity;

            // Lean with the motion; inertia kicks the jiggle.
            if (Mode == CatMode.Dragging)
            {
                roll.Target = Mathf.Clamp(-vx * 1.1f, -12f, 12f);
                pitch.Target = Mathf.Clamp(vz * 1.1f, -12f, 12f);
                roll.Frequency = 10f; roll.Damping = 0.5f;
            }
            else if (Mode != CatMode.Returning) { roll.Target = 0; pitch.Target = 0; }
            else { roll.Target = 0; pitch.Target = 0; }

            if (MotionSettings.Jiggle)
            {
                float ax = (vx - prevVx), az = (vz - prevVz);
                jigX.Velocity -= ax * 0.05f; jigZ.Velocity -= az * 0.05f;
            }
            prevVx = vx; prevVz = vz;

            posX.Tick(dt); posZ.Tick(dt); scale.Tick(dt);
            squash.Tick(dt); lift.Tick(dt); pitch.Tick(dt); roll.Tick(dt);
            shadow.Tick(dt);

            bool secondary = MotionSettings.SecondaryMotion;
            if (secondary)
            {
                // Head and tail lag behind body tilt; ears and tail idle.
                headPitch.Target = -pitch.Value * 0.6f; headRoll.Target = -roll.Value * 0.6f;
                headPitch.Tick(dt); headRoll.Tick(dt);
                if (Mode == CatMode.Dragging) tailYaw.Target = Mathf.Clamp(-vx * 3f, -35f, 35f);
                else tailYaw.Target = Mathf.Sin(time * 1.7f + breathPhase) * (MotionSettings.IdleExtras ? 9f : 0f);
                tailYaw.Tick(dt); tailPitch.Tick(dt); earL.Tick(dt); earR.Tick(dt);
                if (MotionSettings.IdleExtras && Mode != CatMode.Dragging)
                {
                    if (time >= nextEar) { if (rng.NextInt(2) == 0) earL.Kick(380f); else earR.Kick(-380f); nextEar = time + 4f + rng.NextInt(6000) / 1000f; }
                    if (time >= nextTail) { tailPitch.Kick(rng.NextInt(2) == 0 ? 160f : -160f); nextTail = time + 3f + rng.NextInt(5000) / 1000f; }
                }
            }
            if (MotionSettings.Jiggle) { jigX.Tick(dt); jigY.Tick(dt); jigZ.Tick(dt); }

            if (Mode == CatMode.Placed && time >= nextSleep) { expr.SetBase(CatExpression.Sleeping); nextSleep = float.MaxValue; }
            expr.Tick(dt, MotionSettings.IdleBreathing);

            if (Mode == CatMode.Leaving && time >= leaveAt)
            {
                if (scale.Target != 0f) { scale.Target = 0f; scale.Frequency = 7f; scale.Damping = 1f; }
                if (scale.Value < 0.03f) Finished = true;
            }

            // Exact rest: converge to the anchor and snap so animation can never leave the cat off-grid.
            if ((Mode == CatMode.Placed || Mode == CatMode.Returning || Mode == CatMode.Tray) && !settledSnap)
            {
                bool done = posX.SettleIfClose(0.002f) & posZ.SettleIfClose(0.002f) & scale.SettleIfClose(0.002f)
                          & lift.SettleIfClose(0.002f) & squash.SettleIfClose(0.002f) & roll.SettleIfClose(0.05f) & pitch.SettleIfClose(0.05f);
                if (done)
                {
                    posX.SnapTo(posX.Target); posZ.SnapTo(posZ.Target); scale.SnapTo(scale.Target);
                    settledSnap = true;
                    if (Mode == CatMode.Returning) Mode = CatMode.Tray;
                }
            }
            Apply();
        }

        void Apply()
        {
            float intensity = MotionSettings.Intensity;
            var root = v.transform;
            root.position = new Vector3(posX.Value, root.position.y, posZ.Value);
            root.localScale = Vector3.one * scale.Value;

            float breath = 1f;
            if (MotionSettings.IdleBreathing) breath += Mathf.Sin(time * (6.2832f / breathPeriod) + breathPhase) * 0.015f * intensity;
            float a = squash.Value * intensity;
            float sy = Mathf.Max(0.3f, 1f + a);
            float sxz = 1f / Mathf.Sqrt(sy); // volume preserving
            v.Pivot.localPosition = v.PivotRest + Vector3.up * (lift.Value * intensity);
            v.Pivot.localRotation = Quaternion.Euler(pitch.Value, 0f, roll.Value);
            v.Pivot.localScale = new Vector3(sxz, sy * breath, sxz);

            if (MotionSettings.SecondaryMotion)
            {
                v.HeadPivot.localRotation = headRest * Quaternion.Euler(headPitch.Value, 0f, headRoll.Value);
                v.EarL.localRotation = earLRest * Quaternion.Euler(0f, 0f, earL.Value);
                v.EarR.localRotation = earRRest * Quaternion.Euler(0f, 0f, earR.Value);
                v.TailPivot.localRotation = tailRest * Quaternion.Euler(tailPitch.Value, tailYaw.Value, 0f);
            }
            else
            {
                v.HeadPivot.localRotation = headRest; v.EarL.localRotation = earLRest; v.EarR.localRotation = earRRest; v.TailPivot.localRotation = tailRest;
            }
            if (v.ShadowRoot != null) v.ShadowRoot.localScale = shadowBaseScale * shadow.Value;
            deform.SetJiggle(new Vector3(jigX.Value, jigY.Value, jigZ.Value));
        }
    }
}
