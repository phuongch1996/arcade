using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using PocketArcade;
using System;
using System.IO;
[InitializeOnLoad]
public static class RuleProbe {
 static RuleProbe()=>EditorApplication.update+=Run;
 public static void Open(){
    EditorSceneManager.OpenScene("Assets/Scenes/PocketArcade.unity");
    SessionState.SetBool("rules",true); EditorApplication.EnterPlaymode();
 }
 static void Run(){
    if(!EditorApplication.isPlaying || !SessionState.GetBool("rules",false))return;
    SessionState.EraseBool("rules");
    var a=UnityEngine.Object.FindFirstObjectByType<Arcade>();
    int passed=0;File.WriteAllText("Rules.result","");
    foreach(Arcade.Game game in Enum.GetValues(typeof(Arcade.Game))){
        try{bool ok=a.CheckRules(game); if(ok)passed++;
            File.AppendAllText("Rules.result",game+" "+(ok?"PASS":"FAIL")+"\n");}
        catch(Exception e){File.AppendAllText("Rules.result",game+" FAIL "+e+"\n");}
    }
    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkAudio")>=0) {
        try { a.CheckAudio(); File.AppendAllText("Rules.result","Audio PASS\n"); }
        catch(Exception e) {
            File.AppendAllText("Rules.result","Audio FAIL "+e+"\n");
            Debug.LogException(e); EditorApplication.Exit(1); return;
        }
    }
    Debug.Log("LOGIC "+passed);EditorApplication.Exit(passed==Arcade.GameCount?0:1);
 }
}
