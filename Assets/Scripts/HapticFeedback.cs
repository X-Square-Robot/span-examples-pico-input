using System;
using Unity.XR.PXR;
using UnityEngine;

namespace Span.VrInput
{
    // The PC confirms an action and specifies its rhythm. Only the XR main thread touches the actuators.
    internal sealed class HapticFeedback
    {
        public const int MaxGapMs = 500;
        [Serializable]
        sealed class Command
        {
            public int v, count, duration_ms, gap_ms;
            public float amplitude;
            public long seq;
            public string hand;

            public bool Valid => v == 1 && (hand == "left" || hand == "right") &&
                count >= 1 && count <= 2 && duration_ms >= 10 && duration_ms <= 150 &&
                gap_ms >= 0 && gap_ms <= MaxGapMs && amplitude > 0 && amplitude <= 0.5f;
            public PXR_Input.VibrateType Motor => hand == "left" ?
                PXR_Input.VibrateType.LeftController : PXR_Input.VibrateType.RightController;
        }

        Command active;
        int session, remaining;
        double nextPulse;

        public void Reset()
        {
            if (active != null) PXR_Input.SendHapticImpulse(active.Motor, 0f, 0);
            active = null;
            remaining = 0;
            nextPulse = 0;
        }

        public void Update(UsbInputServer server, ControllerSample left, ControllerSample right, double now)
        {
            if (server == null) return;
            int currentSession = server.Session;
            if (session != currentSession)
            {
                Reset();
                session = currentSession;
            }
            if (active != null)
            {
                var controller = active.hand == "left" ? left : right;
                if (!controller.tracked || active.seq <= controller.LastUntracked) Reset();
                else if (now < nextPulse) return;
                else if (remaining == 0) active = null;
            }
            while (active == null)
            {
                string line = server.NextFeedback(session);
                if (line == null) return;
                Command cue;
                try { cue = JsonUtility.FromJson<Command>(line); }
                catch (ArgumentException) { continue; }
                if (cue == null || !cue.Valid) continue;
                var controller = cue.hand == "left" ? left : right;
                // Both hands share one sequence; at 90 Hz, 48 sequence steps span about 267 ms.
                if (!controller.tracked || cue.seq <= controller.LastUntracked ||
                    cue.seq > controller.seq || controller.seq - cue.seq > 48) continue;
                active = cue;
                remaining = cue.count;
            }
            PXR_Input.SendHapticImpulse(active.Motor, active.amplitude, active.duration_ms);
            --remaining;
            nextPulse = now + (active.duration_ms + (remaining == 0 ? 35 : active.gap_ms)) / 1000.0;
        }
    }
}
