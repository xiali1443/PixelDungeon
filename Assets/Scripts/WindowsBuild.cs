#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

namespace EmberMine
{
    public static class WindowsBuild
    {
        [MenuItem("Ember Mine/Build Windows x64 %&#j")]
        public static void Export()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../PixelDungeon_v1.1.1_Win64"));
            Directory.CreateDirectory(output);
            PlayerSettings.bundleVersion="1.1.1";
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.resizableWindow=true;
            AssetDatabase.SaveAssets();
            Debug.Log("[Win64] Building "+output);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Scenes/SampleScene.unity"},
                locationPathName=Path.Combine(output,"PixelDungeon.exe"),
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)
                throw new System.Exception("[Win64] Build failed: "+report.summary.result);
            Debug.Log("[Win64] PASS "+report.summary.totalSize+" bytes");
        }
    }
}
#endif
