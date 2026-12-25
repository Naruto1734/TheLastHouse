using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastHouse.EditorTools
{
    /// <summary>
    /// Batch iOS export for CI (macOS). Exports an Xcode project (no local Unity build).
    /// Usage:
    ///   -executeMethod TheLastHouse.EditorTools.TLHBuildIOS.BuildIOS
    /// Env (optional):
    ///   TLH_IOS_TARGET_OS=15.0   (desired iOS deployment target floor)
    ///   TLH_IOS_EXPORT_PATH=Builds/iOS
    /// </summary>
    public static class TLHBuildIOS
    {
        private const string DefaultTargetOS = "15.0"; // iPhone 7 supports up to iOS 15.8.8; ARM64+IL2CPP
        private const string DefaultExportPath = "Builds/iOS";

        public static void BuildIOS()
        {
            // Ensure scenes/settings are in a known-good state (same as other TLH builds).
            TLHProjectSetup.SetupAll();

            string desired = Environment.GetEnvironmentVariable("TLH_IOS_TARGET_OS");
            if (string.IsNullOrWhiteSpace(desired)) desired = DefaultTargetOS;
            string exportRel = Environment.GetEnvironmentVariable("TLH_IOS_EXPORT_PATH");
            if (string.IsNullOrWhiteSpace(exportRel)) exportRel = DefaultExportPath;

            // iOS player settings (ARM64 / IL2CPP). Keep changes minimal and explicit.
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1); // ARM64
            PlayerSettings.iOS.buildNumber = PlayerSettings.Android.bundleVersionCode.ToString();

            // Request desired deployment target, then read back to report actual accepted value.
            PlayerSettings.iOSTargetOSVersionString = desired;
            string actual = PlayerSettings.iOSTargetOSVersionString;
            Debug.Log("[TLH iOS] Requested iOSTargetOSVersionString=" + desired);
            Debug.Log("[TLH iOS] Final applied iOSTargetOSVersionString=" + actual);
            if (!string.Equals(actual, desired, StringComparison.Ordinal))
            {
                Debug.LogWarning("[TLH iOS] MISMATCH: requested=" + desired + " applied=" + actual +
                    ". Unity 6000.7/packages may require a higher iOS floor; CI will report this value.");
            }
            else
            {
                Debug.Log("[TLH iOS] ACCEPTED: requested and applied iOSTargetOSVersionString match (" + actual + ").");
            }

            // Guard: Unity 6/6000.x generally supports iOS 13+; 15.0 is expected to be accepted.
            // Log a clear verdict for CI logs.
            Version requestedVer;
            Version actualVer;
            bool requestedParsed = Version.TryParse(desired, out requestedVer);
            bool actualParsed = Version.TryParse(actual, out actualVer);
            if (requestedParsed && actualParsed && actualVer < requestedVer)
            {
                Debug.LogError("[TLH iOS] COMPATIBILITY: requested iOS " + desired +
                    " was NOT accepted (final applied " + actual + "). Bump TLH_IOS_TARGET_OS / project floor.");
            }
            else
            {
                Debug.Log("[TLH iOS] COMPATIBILITY: final applied iOS " + actual +
                    " (requested " + desired + ", Unity 6000.7 expected to accept 15.0).");
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string exportPath = Path.GetFullPath(Path.Combine(projectRoot, exportRel));
            if (Directory.Exists(exportPath))
            {
                // Clean previous export to avoid stale Xcode project artifacts.
                Directory.Delete(exportPath, true);
            }
            Directory.CreateDirectory(exportPath);

            BuildPlayerOptions opts = new BuildPlayerOptions();
            opts.scenes = GetEnabledScenePaths();
            opts.locationPathName = exportPath;
            opts.target = BuildTarget.iOS;
            opts.options = BuildOptions.None;

            Debug.Log("[TLH iOS] Exporting Xcode project to: " + exportPath);
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[TLH iOS] Export failed: " + report.summary.result +
                    " errors=" + report.summary.totalErrors);
                throw new Exception("iOS Xcode export failed: " + report.summary.result);
            }

            Debug.Log("[TLH iOS] Xcode export succeeded: " + exportPath +
                " (targetOSVersionString=" + actual + ", scripting=IL2CPP, arch=ARM64)");
        }

        private static string[] GetEnabledScenePaths()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            string[] list = new string[scenes.Length];
            for (int i = 0; i < scenes.Length; i++) list[i] = scenes[i].path;
            return list;
        }
    }
}
