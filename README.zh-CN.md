# SPAN VR Input

[English](README.md) | **简体中文**

SPAN VR Input 运行在 PICO 4 Ultra 企业版头显上，通过 USB 向电脑发送左右手柄的位姿、按键和追踪状态，并接收震动反馈。配套的 [SPAN 工作台][workbench]负责单臂和双臂的手柄映射、快捷键和录制。

## 安装与连接

按[工作台发版说明][workbench-releases]确认配套版本，从 [SPAN VR Input 发布页][pico-releases]下载 APK。安装 APK 时，电脑只需准备 Android SDK Platform-Tools（`adb`）。

1. 在头显开启 USB 调试，用 USB 数据线连接电脑，并在头显中允许调试。
2. 运行 `adb devices -l`，确认头显状态为 `device`。连接多台设备时，将 `ANDROID_SERIAL` 设为头显序列号。
3. 将路径替换为实际下载路径，执行安装命令。

   ```sh
   adb install -r "/path/to/span-pico-input-xxx.apk"
   ```

4. 在头显打开 **SPAN VR Input** 并保持在前台。在工作台点击「连接 PICO」，确认头显显示 `PC connected`，使用中的手柄显示 `tracked`。

如果已下载 [SPAN VR Input 源码][pico]，也可以在仓库根目录运行以下脚本，一次完成安装和启动。省略路径时，脚本使用本地构建的 APK。

```sh
./scripts/install-usb.sh "/path/to/span-pico-input-xxx.apk"
```

## 从源码构建

安装 Git。通过 Unity Hub 安装并激活 **Unity 6000.3.26f1**，勾选 **Android Build Support**、**Android SDK & NDK Tools** 和 **OpenJDK**。首次构建需联网获取 Unity 包及项目固定的 PICO Unity Integration SDK 3.4.0。

在 Unity 编辑器中关闭本项目，然后在仓库根目录运行以下命令。

```sh
./scripts/build.sh
```

- 如使用自定义安装目录，将 `UNITY_EDITOR` 设为 Unity 可执行文件的路径。
- Linux 默认使用无图形批处理。如需限制为单核构建，可运行 `UNITY_BUILD_CPU=2 ./scripts/build.sh`，将 `2` 替换为可用的逻辑 CPU 编号。
- 如需在编辑器中构建，先将目标平台切换到 Android，再选择 **SPAN → Build PICO input APK**。

脚本生成的 APK 位于 `Build/span-pico-input.apk`，日志位于 `Build/unity-build.log`。项目默认使用本机调试签名，Android 包名见 [Unity 项目设置](ProjectSettings/ProjectSettings.asset)。

## 输入协议

工作台通过 ADB 端口转发访问头显回环地址的 TCP 端口 `18765`。协议 **v1** 使用 UTF-8 编码，每行发送一只手柄的 JSON 样本。同一采样帧的左右手柄共用序号，实际采样频率取决于头显渲染帧率。

| 字段 | 含义 |
| --- | --- |
| `hand`、`seq`、`tracked` | 手柄侧别、帧序号和追踪状态 |
| `pos`、`rot` | Unity 追踪空间中的位置（米）和姿态（XYZW 四元数） |
| `grip`、`trigger` | 侧键按下状态和扳机值（0 到 1） |
| `primary`、`secondary` | 左手柄依次对应 X、Y，右手柄依次对应 A、B |

震动命令沿同一连接返回，关联对应手柄的近期 `seq`。实现见 [ControllerSample.cs](Assets/Scripts/ControllerSample.cs)、[UsbInputServer.cs](Assets/Scripts/UsbInputServer.cs) 和 [HapticFeedback.cs](Assets/Scripts/HapticFeedback.cs)。

[workbench]: https://github.com/X-Square-Robot/span-examples-teleop-workbench
[workbench-releases]: https://github.com/X-Square-Robot/span-examples-teleop-workbench/releases
[pico-releases]: https://github.com/X-Square-Robot/span-examples-pico-input/releases
[pico]: https://github.com/X-Square-Robot/span-examples-pico-input
