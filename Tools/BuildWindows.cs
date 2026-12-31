using UnityEditor;
using UnityEngine;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using System;

if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty || EditorApplication.isCompiling)
    throw new Exception("Save scene and finish compilation before building");
var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
if(scenes.Length!=13 || !scenes[0].EndsWith("00_MainMenu.unity"))throw new Exception("Scene list");
PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
PlayerSettings.resizableWindow=true;
PlayerSettings.defaultScreenWidth=1280;
PlayerSettings.defaultScreenHeight=720;
AssetDatabase.SaveAssets();
var output=Path.GetFullPath("../..")+"/HPQ/Windows/HPNY/HPNY.exe";
Directory.CreateDirectory(Path.GetDirectoryName(output));
EditorApplication.delayCall+=()=>{
    try{
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        var s=report.summary;
        File.WriteAllText("Temp/WindowsReport.txt",$"{s.result} {s.totalTime} {s.totalSize} bytes {s.totalErrors} errors {s.totalWarnings} warnings\n"+string.Join("\n",report.steps.SelectMany(step=>step.messages).Where(m=>m.type!=LogType.Log).Select(m=>m.content)));
    }catch(Exception ex){File.WriteAllText("Temp/WindowsReport.txt",ex.ToString());}
};
File.WriteAllText("Temp/WindowsReport.txt","Building");
return output;
