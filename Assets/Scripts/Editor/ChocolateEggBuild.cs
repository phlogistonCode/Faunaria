using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

public static class ChocolateEggBuild
{
    const string FinishedMarker = ".collectorria-build-succeeded";
    const string PendingMarker = ".collectorria-build-pending";
    static readonly string[] PlayerNames = { "Collectorria", "Surprizarium", "Faunaria" };

    static DirectoryInfo BuildsRoot => new DirectoryInfo(Path.Combine(
        Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Builds"));

    [MenuItem("Build/Collectorria Windows x64")]
    public static void Run()
    {
        PlayerSettings.defaultScreenWidth = 480;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        string[] arguments = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(arguments, "-collectorriaBuildPath");
        if (output >= arguments.Length - 1)
            throw new ArgumentException("Missing path after -collectorriaBuildPath");
        string version = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
        string path = Path.GetFullPath(output < 0
            ? Path.Combine(BuildsRoot.FullName, $"Collectorria-{version}", "Collectorria.exe")
            : arguments[output + 1]);
        DirectoryInfo folder = Directory.CreateDirectory(Path.GetDirectoryName(path));
        bool managed = IsBuildFolder(folder, BuildsRoot) &&
            PlayerNames.Contains(Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase);
        if (managed) File.WriteAllText(Path.Combine(folder.FullName, PendingMarker), string.Empty);
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/SampleScene.unity" }, path,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());

        if (managed)
        {
            File.WriteAllText(Path.Combine(folder.FullName, FinishedMarker),
                DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            File.Delete(Path.Combine(folder.FullName, PendingMarker));
            PruneOldBuilds();
        }
        Debug.Log($"Windows player built at {path}");
    }

    public static void PruneOldBuilds()
    {
        DirectoryInfo root = BuildsRoot;
        if (!root.Exists || IsLink(root)) return;

        var oldBuilds = root.EnumerateDirectories()
            .Where(folder => IsBuildFolder(folder, root))
            .Select(folder => (Folder: folder, Completed: CompletedAt(folder)))
            .Where(build => build.Completed.HasValue)
            .OrderByDescending(build => build.Completed)
            .ThenByDescending(build => build.Folder.Name, StringComparer.Ordinal)
            .Skip(2)
            .ToArray();
        if (oldBuilds.Length == 0) return;

        var running = FindRunningBuilds();
        foreach (var build in oldBuilds)
        {
            DirectoryInfo folder = build.Folder;
            try
            {
                folder.Refresh();
                if (!IsBuildFolder(folder, root) || !CompletedAt(folder).HasValue) continue;
                if (running.Contains(folder.FullName) || ContainsLinks(folder))
                {
                    Debug.LogWarning($"Skipped old build in use or containing links: {folder.FullName}");
                    continue;
                }
                folder.Delete(recursive: true);
                Debug.Log($"Removed old Windows build: {folder.FullName}");
            }
            catch (IOException error) { Debug.LogWarning(error.Message); }
            catch (UnauthorizedAccessException error) { Debug.LogWarning(error.Message); }
        }
    }

    static DateTime? CompletedAt(DirectoryInfo folder)
    {
        if (!File.Exists(Path.Combine(folder.FullName, "UnityPlayer.dll")) ||
            File.Exists(Path.Combine(folder.FullName, PendingMarker))) return null;

        foreach (string player in PlayerNames)
        {
            var data = new FileInfo(Path.Combine(folder.FullName, player + "_Data", "globalgamemanagers"));
            if (!data.Exists || !File.Exists(Path.Combine(folder.FullName, player + ".exe"))) continue;
            var marker = new FileInfo(Path.Combine(folder.FullName, FinishedMarker));
            return marker.Exists ? marker.LastWriteTimeUtc : data.LastWriteTimeUtc;
        }
        return null;
    }

    static bool IsBuildFolder(DirectoryInfo folder, DirectoryInfo root) =>
        folder.Exists && root.Exists && !IsLink(root) && !IsLink(folder) &&
        string.Equals(folder.Parent?.FullName, root.FullName, StringComparison.OrdinalIgnoreCase);

    static bool IsLink(FileSystemInfo item) => (item.Attributes & FileAttributes.ReparsePoint) != 0;

    static bool ContainsLinks(DirectoryInfo folder)
    {
        foreach (var item in folder.EnumerateFileSystemInfos())
            if (IsLink(item) || (item is DirectoryInfo subfolder && ContainsLinks(subfolder))) return true;
        return false;
    }

    static HashSet<string> FindRunningBuilds()
    {
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string player in PlayerNames)
        foreach (var process in Process.GetProcessesByName(player))
        {
            using (process)
            {
                try
                {
                    string executable = process.MainModule?.FileName;
                    if (executable != null) folders.Add(Path.GetDirectoryName(executable));
                }
                catch (InvalidOperationException) { }
                catch (Win32Exception) { }
            }
        }
        return folders;
    }
}
