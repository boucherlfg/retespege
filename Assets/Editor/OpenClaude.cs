using System.Diagnostics;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

/// <summary>
/// Opens Claude Code (the `claude` CLI) in a new terminal window at the project root.
/// Menu: Tools/Claude/Open Claude (Ctrl+Alt+C) and a main-toolbar button.
/// </summary>
public static class OpenClaude
{
    [MainToolbarElement("Claude/Open Claude", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateToolbarButton()
    {
        var content = new MainToolbarContent("Claude", "Open Claude Code in a terminal at the project root");
        return new MainToolbarButton(content, Open);
    }

    [MenuItem("Tools/Claude/Open Claude %&c")]
    public static void Open()
    {
        string root = System.IO.Directory.GetParent(Application.dataPath).FullName;

        // New console window, stays open (/k) after claude exits.
        var psi = new ProcessStartInfo("cmd.exe", "/c start \"Claude Code\" /D \"" + root + "\" cmd.exe /k claude")
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        Process.Start(psi);
    }
}
