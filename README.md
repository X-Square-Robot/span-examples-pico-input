# SPAN VR Input

**English** | [简体中文](README.zh-CN.md)

SPAN VR Input runs on the PICO 4 Ultra Enterprise headset. It sends both controllers’ poses, button inputs, and tracking status to the computer over USB and receives haptic feedback. The companion [SPAN workbench][workbench] handles arm mapping, shortcuts, and recording for single-arm and dual-arm setups.

## Install and connect

Check the [workbench release notes][workbench-releases] for the required APK version and download it from [SPAN VR Input releases][pico-releases]. You only need Android SDK Platform-Tools (`adb`) on the computer to install the APK.

1. Enable USB debugging on the headset, connect it with a USB data cable, and approve the debugging request.
2. Run `adb devices -l` and check that the headset is listed as `device`. If several devices are connected, set `ANDROID_SERIAL` to the headset serial number.
3. Install the APK using its actual path.

   ```sh
   adb install -r "/path/to/span-pico-input-xxx.apk"
   ```

4. Open **SPAN VR Input** and keep it in the foreground. In the workbench, select **Connect PICO**. Check for `PC connected` on the headset and `tracked` for each controller in use.

If you have the [SPAN VR Input source code][pico], you can install and launch the app in one step from the repository root. Omit the path to use the local build.

```sh
./scripts/install-usb.sh "/path/to/span-pico-input-xxx.apk"
```

## Build from source

Install Git. In Unity Hub, install and activate **Unity 6000.3.26f1** with **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK**. The first build needs internet access to fetch Unity packages and the pinned PICO Unity Integration SDK 3.4.0.

Close this project in the Unity Editor and run the following command from the repository root.

```sh
./scripts/build.sh
```

- Set `UNITY_EDITOR` to the Unity executable if it is installed in a custom location.
- On Linux, the script runs without graphics. To limit the build to one available logical CPU, use `UNITY_BUILD_CPU=2 ./scripts/build.sh` with the appropriate CPU number.
- To build in the editor, switch the active platform to Android and select **SPAN → Build PICO input APK**.

The script writes the APK to `Build/span-pico-input.apk` and the log to `Build/unity-build.log`. The project uses the local debug signing key by default. See [Unity project settings](ProjectSettings/ProjectSettings.asset) for the Android application ID.

## Input protocol

The workbench uses ADB forwarding to reach TCP port `18765` on the headset’s loopback interface. Protocol **v1** sends one UTF-8 JSON object per line per controller. Both hands share a sequence number for each sampled frame. The sampling rate depends on the headset’s frame rate.

| Field | Meaning |
| --- | --- |
| `hand`, `seq`, `tracked` | Controller side, frame sequence number, and tracking status |
| `pos`, `rot` | Position in metres in Unity tracking space and orientation as an XYZW quaternion |
| `grip`, `trigger` | Grip button state and trigger value from 0 to 1 |
| `primary`, `secondary` | Left controller X/Y, right controller A/B |

Haptic commands return over the same connection and reference a recent `seq` for the target hand. See [ControllerSample.cs](Assets/Scripts/ControllerSample.cs), [UsbInputServer.cs](Assets/Scripts/UsbInputServer.cs), and [HapticFeedback.cs](Assets/Scripts/HapticFeedback.cs).

[workbench]: https://github.com/X-Square-Robot/span-examples-teleop-workbench
[workbench-releases]: https://github.com/X-Square-Robot/span-examples-teleop-workbench/releases
[pico-releases]: https://github.com/X-Square-Robot/span-examples-pico-input/releases
[pico]: https://github.com/X-Square-Robot/span-examples-pico-input
