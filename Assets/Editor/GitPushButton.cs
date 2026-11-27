using System.Diagnostics;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

/// <summary>
/// One-click "git add --all; git commit; git push origin main" from the repo root.
/// Opens a terminal so `git commit` launches your configured editor and you can write the message.
/// If you abort the commit (empty message / close editor), the push is skipped.
/// Available as a main-toolbar button and as menu item Tools/Git/Commit & Push (Ctrl+Alt+P).
/// </summary>
public static class GitPushButton
{
    [MainToolbarElement("Git/Commit & Push", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateToolbarButton()
    {
        var content = new MainToolbarContent("Git Push", "git add --all, commit (edit message), push origin main");
        return new MainToolbarButton(content, CommitAndPush);
    }

    [MenuItem("Tools/Git/Commit && Push %&p")]
    public static void CommitAndPush()
    {
        AssetDatabase.SaveAssets();

        // Assets/.. = repo root.
        string root = System.IO.Directory.GetParent(Application.dataPath).FullName;

        // New console window, stays open (/k) so you can see the result.
        // && chain: push only runs if add and commit both succeed.
        string cmd = "git add --all && git commit && git push origin main";
        var psi = new ProcessStartInfo("cmd.exe", "/c start \"Git Commit & Push\" /D \"" + root + "\" cmd.exe /k \"" + cmd + "\"")
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        Process.Start(psi);
    }
}
