using System;
using UnityEngine;
using UnityEngine.XR;

namespace Span.VrInput
{
    // Field names are the v1 wire contract. Position is in metres in Unity tracking space.
    [Serializable]
    public sealed class ControllerSample
    {
        public int v = 1;
        public long seq;
        public string hand;
        public bool tracked;
        public bool haptics = true;
        public int haptic_max_gap_ms = HapticFeedback.MaxGapMs;
        public long LastUntracked { get; private set; }
        public float[] pos = new float[3];
        public float[] rot = { 0, 0, 0, 1 };
        public bool grip;
        public float trigger;
        public bool primary;
        public bool secondary;

        public ControllerSample(string handName) { hand = handName; }

        public void Read(InputDevice device, long sequence)
        {
            if (!tracked) LastUntracked = seq;
            seq = sequence;
            tracked = false;
            grip = primary = secondary = false;
            trigger = 0;
            Array.Clear(pos, 0, pos.Length);
            Array.Clear(rot, 0, rot.Length);
            rot[3] = 1;

            if (!device.isValid || (device.characteristics & InputDeviceCharacteristics.Controller) == 0) return;
            const InputTrackingState required = InputTrackingState.Position | InputTrackingState.Rotation;
            if (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) || !isTracked ||
                !device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state) ||
                (state & required) != required ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation) ||
                !device.TryGetFeatureValue(CommonUsages.gripButton, out bool side) ||
                !device.TryGetFeatureValue(CommonUsages.trigger, out float index) ||
                !device.TryGetFeatureValue(CommonUsages.primaryButton, out bool firstButton) ||
                !device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondButton)) return;

            float rotationLength = Quaternion.Dot(rotation, rotation);
            if (!Finite(position.x) || !Finite(position.y) || !Finite(position.z) || !Finite(index) ||
                !Finite(rotationLength) || rotationLength < 0.5f || rotationLength > 1.5f) return;
            rotation = rotation.normalized;
            pos[0] = position.x; pos[1] = position.y; pos[2] = position.z;
            rot[0] = rotation.x; rot[1] = rotation.y; rot[2] = rotation.z; rot[3] = rotation.w;
            grip = side; trigger = Mathf.Clamp01(index); primary = firstButton; secondary = secondButton;
            tracked = true;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
