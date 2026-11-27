using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// One-click "git add --all; git commit; git push origin main" from the repo root.
/// Available as a button in Unity's main toolbar and as menu item Tools/Git/Commit & Push (Ctrl+Alt+P).
/// </summary>
public static class GitPushButton
{
    static bool running;

    [MainToolbarElement("Git/Commit & Push", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateToolbarButton()
    {
        var content = new MainToolbarContent("Git Push", "git add --all, commit, and push origin main");
        return new MainToolbarButton(content, CommitAndPush);
    }

    [MenuItem("Tools/Git/Commit && Push %&p")]
    public static void CommitAndPush()
    {
        if (running) { Debug.LogWarning("[Git] Already running."); return; }
        running = true;

        // Assets/.. = repo root (Unity project root is the repo root here).
        string root = System.IO.Directory.GetParent(Application.dataPath).FullName;
        string message = "Update " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        AssetDatabase.SaveAssets();
        Debug.Log("[Git] Starting commit & push...");

        Task.Run(() =>
        {
            var log = new StringBuilder();
            bool ok = Run(root, "add --all", log)
                   && RunCommit(root, message, log)
                   && Run(root, "push origin main", log);
            return (ok, log.ToString());
        }).ContinueWith(t =>
        {
            // Back on the main thread on next editor tick.
            EditorApplication.delayCall += () =>
            {
                running = false;
                if (t.IsFaulted) { Debug.LogError("[Git] " + t.Exception?.GetBaseException().Message); return; }
                var (ok, output) = t.Result;
                if (ok) Debug.Log("[Git] Done.\n" + output);
                else Debug.LogError("[Git] Failed.\n" + output);
            };
        });
    }

    // "nothing to commit" returns exit code 1; treat as success so push still happens.
    static bool RunCommit(string dir, string message, StringBuilder log)
    {
        int code = Exec(dir, "commit -m \"" + message + "\"", log);
        return code == 0 || log.ToString().Contains("nothing to commit");
    }

    static bool Run(string dir, string args, StringBuilder log) => Exec(dir, args, log) == 0;

    static int Exec(string dir, string args, StringBuilder log)
    {
        log.AppendLine("> git " + args);
        var psi = new ProcessStartInfo("git", args)
        {
            WorkingDirectory = dir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var p = Process.Start(psi);
        string stdout = p.StandardOutput.ReadToEnd();
        string stderr = p.StandardError.ReadToEnd();
        p.WaitForExit();
        log.AppendLine(stdout).AppendLine(stderr);
        return p.ExitCode;
    }
}
