#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MestreDaObra.EditorTools
{
    /// <summary>Menu: Mestre da Obra > Configurar para Android (retrato, IL2CPP, ARM64).</summary>
    public static class MobileSetup
    {
        [MenuItem("Mestre da Obra/Configurar para Android")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "MestreDaObra";
            PlayerSettings.productName = "Mestre da Obra";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mestredaobra.game");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;

            Debug.Log("Mestre da Obra: configurações Android aplicadas. Agora: File > Build Profiles/Settings > Android > Build.");
        }
    }
}
#endif
