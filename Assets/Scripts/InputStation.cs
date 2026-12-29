using System.Collections.Generic;
using System.Net.Sockets;
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR;

namespace Span.VrInput
{
    public sealed class InputStation : MonoBehaviour
    {
        readonly ControllerSample left = new ControllerSample("left");
        readonly ControllerSample right = new ControllerSample("right");
        readonly List<XRInputSubsystem> systems = new List<XRInputSubsystem>();
        XRInputSubsystem origin;
        UsbInputServer server;
        readonly HapticFeedback haptics = new HapticFeedback();
        bool focused, paused;
        long sequence;
        int lastSampleFrame = -1;
        double nextStatus, nextBind, nextRefreshCheck;
        string bindError;
        TextMesh status;

        void OnEnable() { Application.onBeforeRender += SampleControllers; }

        void OnDisable()
        {
            Application.onBeforeRender -= SampleControllers;
            ResetOrigin();
        }

        void Awake()
        {
            focused = Application.isFocused;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var cameraObject = new GameObject("Head");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.063f, 0.08f);
            camera.nearClipPlane = 0.03f;
            var poseDriver = cameraObject.AddComponent<TrackedPoseDriver>();
            poseDriver.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice, TrackedPoseDriver.TrackedPose.Center);
            var label = new GameObject("Connection status");
            label.transform.SetParent(cameraObject.transform, false);
            label.transform.localPosition = new Vector3(0, 0, 1.7f);
            status = label.AddComponent<TextMesh>();
            status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = status.font.material;
            status.anchor = TextAnchor.MiddleCenter;
            status.alignment = TextAlignment.Center;
            status.fontSize = 70;
            status.characterSize = 0.006f;
        }

        void Update()
        {
            if (!focused || paused) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (origin == null || !origin.running)
            {
                if (origin != null) ResetOrigin();
                systems.Clear();
                SubsystemManager.GetSubsystems(systems);
                foreach (var item in systems)
                {
                    if (!item.running) continue;
                    origin = item;
                    origin.trackingOriginUpdated += OnOriginChanged;
                    break;
                }
            }
            if (server == null && now >= nextBind)
            {
                try { server = new UsbInputServer(); bindError = null; }
                catch (SocketException ex) { bindError = ex.SocketErrorCode.ToString(); nextBind = now + 1; }
            }
            if (origin != null && now >= nextRefreshCheck) SelectDisplayRate(now);
            haptics.Update(server, left, right, now);
            if (now >= nextStatus)
            {
                nextStatus = now + 0.2;
                string connection = bindError != null ? "USB listener: " + bindError :
                    (server?.Connected == true ? "PC connected" : "Waiting for PC over USB");
                status.text = "SPAN | VR Input\n" + connection + "\nLeft: " +
                    (left.tracked ? "tracked" : "untracked") + "     Right: " + (right.tracked ? "tracked" : "untracked");
            }
        }

        void SelectDisplayRate(double now)
        {
            // The runtime can return an empty list while the XR session is starting.
            nextRefreshCheck = now + 2;
            float[] rates = PXR_System.GetDisplayFrequenciesAvailable();
            if (rates == null) return;
            float best = 0;
            foreach (float hz in rates)
                if ((hz == 72 || hz == 90 || hz == 120) && hz > best) best = hz;
            if (best == 0) return;
            nextRefreshCheck = double.PositiveInfinity;
            if (!Mathf.Approximately(PXR_System.GetSystemDisplayFrequency(), best))
                PXR_System.SetSystemDisplayFrequency(best);
        }

        void SampleControllers()
        {
            // Read the latest XR state once per rendered frame, even if rendering invokes this callback again.
            int frame = Time.frameCount;
            if (!focused || paused || frame == lastSampleFrame) return;
            lastSampleFrame = frame;
            bool hasInput = origin != null && origin.running;
            left.Read(hasInput ? InputDevices.GetDeviceAtXRNode(XRNode.LeftHand) : default, ++sequence);
            right.Read(hasInput ? InputDevices.GetDeviceAtXRNode(XRNode.RightHand) : default, ++sequence);
            if (server != null && server.Connected)
                server.Publish(JsonUtility.ToJson(left) + "\n" + JsonUtility.ToJson(right) + "\n");
        }

        void StopSending()
        {
            haptics.Reset();
            server?.Dispose();
            server = null;
            nextBind = Time.realtimeSinceStartupAsDouble + 0.15;
        }

        void ResetOrigin()
        {
            if (origin != null) origin.trackingOriginUpdated -= OnOriginChanged;
            origin = null;
            nextRefreshCheck = 0;
            StopSending();
        }

        void OnOriginChanged(XRInputSubsystem system) { StopSending(); }
        void OnApplicationPause(bool value) { paused = value; if (value) ResetOrigin(); }
        void OnApplicationFocus(bool value) { focused = value; if (!value) ResetOrigin(); }
    }
}
