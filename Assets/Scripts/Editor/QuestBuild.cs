using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Why.EditorTools
{
    /// <summary>
    /// Meta Quest build, hands-only: configures OpenXR (Meta Quest feature, hand tracking and Meta's hand aim, no
    /// controller profiles, single-pass instanced) for Android only (<see cref="QuestHandsManifest"/> marks hand
    /// tracking required), sets the Android player settings Quest needs, and builds an APK of both scenes. Desktop keeps
    /// running without XR (no loader is assigned to Standalone).
    ///
    /// Menu: Why > Quest > Configure XR / Build APK. Batch:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Why.EditorTools.QuestBuild.BuildFromCommandLine
    /// writes Builds/Quest/why.apk (override with -questApk path).
    /// </summary>
    public static class QuestBuild
    {
        public const string PackageId = "io.primitive.why";
        public const string DefaultApk = "Builds/Quest/why.apk";
        const string XrFolder = "Assets/XR";
        const string IconPath = "Assets/Branding/WhyIcon.png";
        const string IconForegroundPath = "Assets/Branding/WhyIconForeground.png";
        const string SplashPath = "Assets/Branding/WhySplash.png";
        const string XrSettingsPath = XrFolder + "/XRGeneralSettingsPerBuildTarget.asset";

        static readonly string[] Scenes = { "Assets/Scenes/Why.unity", "Assets/Scenes/Economy.unity", "Assets/Scenes/Personal.unity" };

        [MenuItem("Why/Quest/Configure XR")]
        public static void Configure()
        {
            ConfigurePlayer();
            ConfigureXrManagement();
            ConfigureOpenXr();
            AssetDatabase.SaveAssets();
            Debug.Log("[Why] Quest: XR and Android settings configured");
        }

        [MenuItem("Why/Quest/Build APK")]
        public static void BuildMenu() => Build(DefaultApk);

        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-questApk");
            string apk = i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultApk;
            bool configureOnly = args.Contains("-questConfigureOnly");
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                {
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                }

                if (configureOnly)
                {
                    Configure();
                    EditorApplication.Exit(0);
                    return;
                }

                bool ok = Build(apk);
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogError("[Why] Quest build failed: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static bool Build(string apk)
        {
            Configure();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(apk)) ?? ".");
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.buildAppBundle = false;
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[Why] Quest build {s.result}: {apk} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, " +
                      $"{s.totalTime.TotalMinutes:0.0} min)");
            return s.result == BuildResult.Succeeded;
        }

        static void ConfigurePlayer()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Why";
            PlayerSettings.companyName = "Primitive";
            PlayerSettings.SetApplicationIdentifier(android, PackageId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Minimal);
            EditorUserBuildSettings.SetPlatformSettings("Android", "AndroidBuildType", "Release");

            // the graph is the brand: its icon on the launcher (Tools/make-branding.sh renders it), no engine splash
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                // Android icon kinds: adaptive (the graph as the background layer, nothing on top), round and legacy
                Texture2D clear = AssetDatabase.LoadAssetAtPath<Texture2D>(IconForegroundPath);
                foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
                    foreach (PlatformIcon i in icons)
                    {
                        // the picture lies at the back and nothing on top; since Unity 6.7 an adaptive icon wants its third layer too (the one-colour one)
                        var layers = new Texture2D[Mathf.Max(1, Mathf.Clamp(2, i.minLayerCount, i.maxLayerCount))];
                        for (int k = 0; k < layers.Length; k++) layers[k] = k == 0 || clear == null ? icon : clear;
                        i.SetTextures(layers);
                    }

                    PlayerSettings.SetPlatformIcons(android, kind, icons);
                }
            }
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = Color.black;
        }

        static void ConfigureXrManagement()
        {
            if (!AssetDatabase.IsValidFolder(XrFolder)) AssetDatabase.CreateFolder("Assets", "XR");

            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XrSettingsPath);
                if (perTarget == null)
                {
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, XrSettingsPath);
                }

                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
            }

            foreach (BuildTargetGroup group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
            {
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            }

            // Quest starts in XR; the desktop never loads a provider
            XRGeneralSettings androidSettings = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            androidSettings.InitManagerOnStart = true;
            XRManagerSettings androidManager = perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!androidManager.activeLoaders.Any(l => l != null && l.GetType().FullName == typeof(OpenXRLoader).FullName))
            {
                XRPackageMetadataStore.AssignLoader(androidManager, typeof(OpenXRLoader).FullName, BuildTargetGroup.Android);
            }

            XRGeneralSettings standalone = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
            standalone.InitManagerOnStart = false;

            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(androidSettings);
            EditorUtility.SetDirty(androidManager);
        }

        static void ConfigureOpenXr()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (settings == null)
            {
                throw new InvalidOperationException("OpenXR settings for Android are missing (is com.unity.xr.openxr installed?)");
            }

            settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;

            // the headset's own splash while the app starts: the graph and its name
            MetaQuestFeature quest = settings.GetFeature<MetaQuestFeature>();
            Texture2D splash = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashPath);
            if (quest != null && splash != null && quest.systemSplashScreen != splash)
            {
                quest.systemSplashScreen = splash;
                EditorUtility.SetDirty(quest);
            }
            settings.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;

            // the middle of each eye's view is drawn sharp and its edge coarser, only as much as the load asks for: this picture is
            // light upon light over the whole view. Without following the eyes: that would ask for a permission (XrSession sets the level)
            FoveatedRenderingFeature fovea = settings.GetFeature<FoveatedRenderingFeature>();
            if (fovea != null)
            {
                fovea.enabled = true;
                settings.foveatedRenderingApi = OpenXRSettings.BackendFovationApi.SRPFoveation;
                Set(fovea, "useEyeTracking", p => p.boolValue = false);
                Set(fovea, "m_EnableDynamicFoveation", p => p.boolValue = true);
            }

            // what one eye never sees is not drawn for it, in every pass; for that both eyes must look out alike
            if (quest != null)
            {
                Set(quest, "m_symmetricProjection", p => p.boolValue = true);
                Set(quest, "targetDevices", p =>
                {
                    // the first Quest can do neither (and Meta dropped it)
                    for (int i = 0; i < p.arraySize; i++)
                    {
                        SerializedProperty device = p.GetArrayElementAtIndex(i);
                        if (device.FindPropertyRelative("manifestName").stringValue == "quest") device.FindPropertyRelative("enabled").boolValue = false;
                    }
                });
                Set(quest, "m_multiviewRenderRegionsOptimizationMode", p => p.intValue = (int)OpenXRSettings.MultiviewRenderRegionsOptimizationMode.AllPasses);
                Set(quest, "m_hasMigratedMultiviewRenderRegions", p => p.boolValue = true);
            }

            // hands only: the Quest feature, joints (XR Hands) and Meta's aim pose and pinches; no controller profiles
            foreach (OpenXRFeature f in settings.GetFeatures())
            {
                bool want = f is MetaQuestFeature || f is HandTracking || f is MetaHandTrackingAim;
                bool controller = f is OculusTouchControllerProfile || f is MetaQuestTouchPlusControllerProfile ||
                                  f is MetaQuestTouchProControllerProfile;
                if (want && !f.enabled || controller && f.enabled)
                {
                    f.enabled = want;
                    EditorUtility.SetDirty(f);
                }
            }

            EditorUtility.SetDirty(settings);
        }

        /// <summary>Writes a setting its package keeps private.</summary>
        static void Set(UnityEngine.Object of, string field, Action<SerializedProperty> write)
        {
            using SerializedObject o = new SerializedObject(of);
            SerializedProperty p = o.FindProperty(field);
            if (p == null)
            {
                Debug.LogWarning($"[Why] Quest: {of.GetType().Name} has no setting {field} any more");
                return;
            }

            write(p);
            o.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(of);
        }
    }
}
