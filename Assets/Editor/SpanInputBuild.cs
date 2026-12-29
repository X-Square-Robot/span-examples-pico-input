using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SpanInputBuild
{
    [MenuItem("SPAN/Build PICO input APK")]
    public static void BuildAndroid()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new BuildFailedException("Install Android Build Support (SDK/NDK and OpenJDK) for this Unity editor.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Switch the active build platform to Android, or run scripts/build.sh.");
        const string scene = "Assets/Scenes/Input.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
            throw new BuildFailedException("Missing input scene: " + scene);
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build/span-pico-input.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scene }, target = BuildTarget.Android, locationPathName = output,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("APK build did not succeed: " + report.summary.result);
        Debug.Log("PICO input APK: " + output);
    }
}
