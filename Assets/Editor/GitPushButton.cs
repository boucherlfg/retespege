using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// "git add --all; git commit; git push origin main" from the repo root, fully headless (no terminal window).
/// Opens a small window where you write the commit message, then runs git in the background
/// and reports the result in the Console. Push is skipped if add or commit fails.
/// Toolbar button "Git Push" or menu Tools/Git/Commit & Push (Ctrl+Alt+P).
/// </summary>
public class GitPushWindow : EditorWindow
{
    string message = "";
    string status = "";
    bool running;
    Vector2 scroll;

    [MainToolbarElement("Git/Commit & Push", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateToolbarButton()
    {
        var content = new MainToolbarContent("Git Push", "git add --all, commit (write message), push origin main");
        return new MainToolbarButton(content, ShowWindow);
    }

    [MenuItem("Tools/Git/Commit && Push %&p")]
    public static void ShowWindow()
    {
        var w = GetWindow<GitPushWindow>(true, "Git Commit & Push", true);
        w.minSize = new Vector2(420, 180);
        w.Show();
    }

    void OnGUI()
    {
        GUILayout.Label("Commit message", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        message = EditorGUILayout.TextArea(message, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();

        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.None);

        using (new EditorGUI.DisabledScope(running || string.IsNullOrWhiteSpace(message)))
        {
            if (GUILayout.Button(running ? "Working..." : "Commit & Push", GUILayout.Height(28)))
                Run();
        }
    }

    void Run()
    {
        running = true;
        status = "Running...";
        AssetDatabase.SaveAssets();

        string root = System.IO.Directory.GetParent(Application.dataPath).FullName;
        string msg = message;

        Task.Run(() =>
        {
            var log = new StringBuilder();
            bool ok = Exec(root, "add --all", null, log)
                   && Exec(root, "commit -F -", msg, log)
                   && Exec(root, "push origin main", null, log);
            return (ok, log.ToString());
        }).ContinueWith(t =>
        {
            EditorApplication.delayCall += () =>
            {
                running = false;
                if (t.IsFaulted)
                {
                    status = t.Exception?.GetBaseException().Message;
                    Debug.LogError("[Git] " + status);
                }
                else
                {
                    var (ok, output) = t.Result;
                    status = (ok ? "Done.\n" : "Failed.\n") + output;
                    if (ok) { message = ""; Debug.Log("[Git] Done.\n" + output); Close(); return; }
                    else Debug.LogError("[Git] Failed.\n" + output);
                }
                Repaint();
            };
        });
    }

    static bool Exec(string dir, string args, string stdin, StringBuilder log)
    {
        log.AppendLine("> git " + args);
        var psi = new ProcessStartInfo("git", args)
        {
            WorkingDirectory = dir,
            RedirectStandardInput = stdin != null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0"; // never block waiting for credentials

        using var p = Process.Start(psi);
        if (stdin != null)
        {
            p.StandardInput.Write(stdin);
            p.StandardInput.Close();
        }
        // Read stderr async to avoid pipe-buffer deadlock.
        var errTask = p.StandardError.ReadToEndAsync();
        string stdout = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        log.AppendLine(stdout).AppendLine(errTask.Result);
        return p.ExitCode == 0;
    }
}
