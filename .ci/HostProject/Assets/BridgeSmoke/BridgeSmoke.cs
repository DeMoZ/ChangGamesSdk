using System;
using System.Runtime.InteropServices;
using KruChaang.Games;
using Newtonsoft.Json;
using UnityEngine;

public class BridgeSmoke : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void KcSmoke_Report(string text);
#endif

    private HostBridge bridge;
    private bool paused;
    private bool confirmExit;
    private int tokenLength;
    private string note = string.Empty;
    private string lastReport;
    private string parsedPlayerId;

    private void Start()
    {
        var options = new HostBridgeOptions { LogTraffic = Debug.isDebugBuild };
        if (Debug.isDebugBuild)
        {
            options.ExtraHostOrigins.Add("http://localhost:8001");
        }

        var parsed = JsonConvert.DeserializeObject<BackendPlayer>("{\"playerId\":\"smoke-player-7\",\"env\":\"dev\",\"signInProvider\":\"guest\"}");
        parsedPlayerId = parsed == null ? "parse failed" : parsed.PlayerId;
        bridge = HostBridge.Create(options);
        bridge.Paused += OnPaused;
        bridge.Resumed += OnResumed;
        bridge.BackRequested += OnBack;
    }

    private void OnPaused()
    {
        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void OnResumed()
    {
        paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void OnBack()
    {
        confirmExit = true;
    }

    private async void RefreshToken()
    {
        try
        {
            var token = await bridge.RequestTokenAsync();
            tokenLength = token.Length;
            note = "Token refreshed";
        }
        catch (Exception exception)
        {
            note = $"Refresh failed: {exception.Message}";
        }
    }

    private string StateText()
    {
        if (!bridge.Started.IsCompleted)
        {
            return "Waiting for host";
        }

        var result = bridge.Started.Result;
        if (!result.IsHosted)
        {
            return "Standalone";
        }

        var via = result.Mode == HostMode.Navigate ? "navigate" : "bridge";
        return $"Hosted {EnvironmentTable.ToWireName(result.Launch.Environment)} via {via}";
    }

    private void OnGUI()
    {
        var scale = Mathf.Max(1f, Screen.height / 480f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        var state = StateText();
        var launch = bridge.Launch;
        var length = launch != null && tokenLength == 0 ? launch.Token.Length : tokenLength;
        var report = $"{state} | paused={paused} | platform={(launch == null ? "-" : launch.Platform)} | token={length} | player={parsedPlayerId} | {note}";
        if (report != lastReport)
        {
            lastReport = report;
            Report(report);
        }

        GUILayout.BeginArea(new Rect(10, 10, 440, 440));
        GUILayout.Label($"State: {state}");
        GUILayout.Label($"Environment: {(launch == null ? "-" : EnvironmentTable.ToWireName(launch.Environment))}");
        GUILayout.Label($"Platform: {(launch == null ? "-" : launch.Platform)}");
        GUILayout.Label($"Paused: {paused}");
        GUILayout.Label($"Token length: {length}");
        GUILayout.Label($"Parsed player id: {parsedPlayerId}");
        GUILayout.Label(note);
        if (GUILayout.Button("Refresh token"))
        {
            RefreshToken();
        }

        if (GUILayout.Button("Exit"))
        {
            note = bridge.Exit("player") ? "Exit sent" : "No host";
        }

        if (confirmExit)
        {
            GUILayout.Label("Exit the game?");
            if (GUILayout.Button("Exit"))
            {
                confirmExit = false;
                bridge.Exit("back");
            }

            if (GUILayout.Button("Stay"))
            {
                confirmExit = false;
            }
        }

        GUILayout.EndArea();
    }

    private static void Report(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        KcSmoke_Report(text);
#endif
    }
}
