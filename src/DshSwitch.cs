using System;
using System.IO;
using System.Text.Json;
#if PORTABLE
using Avalonia.Threading;
#else
using System.Windows.Threading;
#endif

namespace Pulse {
    // DSH persists its bundle switch before reloading the plugin. A detached
    // window can still be running when its host context has already gone away.
    // Only opt in for a window explicitly launched by the desktop plugin.
    internal sealed class DshSwitch {
        readonly string manifest;
        DateTime enabledWrite;
        long enabledSize = -1;
        bool sawOff;

        DshSwitch(string path) { manifest = path; }

        internal static DshSwitch FromArgs(string[] args) {
            if (args == null || args.Length != 2 || args[0] != "--dsh-profile") return null;
            try {
                var dir = new DirectoryInfo(args[1]);
                if (!Path.IsPathRooted(args[1]) || dir.Name != "desktop" || !dir.Exists) return null;
                return new DshSwitch(Path.Combine(dir.FullName, "package.json"));
            } catch (Exception ex) {
                if (ex is IOException || ex is ArgumentException || ex is NotSupportedException ||
                    ex is UnauthorizedAccessException) return null;
                throw;
            }
        }

        bool? Enabled() {
            try {
                var file = new FileInfo(manifest);
                if (!file.Exists || file.Length > 1024 * 1024 ||
                    (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
                if (file.LastWriteTimeUtc == enabledWrite && file.Length == enabledSize) return true;
                using (var json = JsonDocument.Parse(File.ReadAllText(manifest))) {
                    JsonElement dsh, profile, bundles;
                    var root = json.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("dsh", out dsh) ||
                        dsh.ValueKind != JsonValueKind.Object || !dsh.TryGetProperty("profile", out profile) ||
                        profile.ValueKind != JsonValueKind.Object || !profile.TryGetProperty("bundles", out bundles) ||
                        bundles.ValueKind != JsonValueKind.Array) return null;
                    foreach (var item in bundles.EnumerateArray()) {
                        if (item.ValueKind != JsonValueKind.String) return null;
                        if (item.GetString() == "dsh-plugin-dafeiyu") {
                            enabledWrite = file.LastWriteTimeUtc;
                            enabledSize = file.Length;
                            return true;
                        }
                    }
                    return false;
                }
            } catch (IOException) { return null; }
              catch (UnauthorizedAccessException) { return null; }
              catch (JsonException) { return null; }
        }

        // Two valid observations protect rapid off/on toggles, replacement
        // writes and a temporarily unavailable configuration. Never kill a PID.
        internal bool ShouldClose() {
            bool off = Enabled() == false;
            bool close = off && sawOff;
            sawOff = off;
            return close;
        }
    }

    partial class Widget {
        DispatcherTimer dshTimer;
        void BindDshSwitch(string[] args) {
            var state = DshSwitch.FromArgs(args);
            if (state == null || dshTimer != null) return;
            // Separate from animation and metering timers, which slow down or
            // stop in the tray. Close() uses the normal save and audio cleanup.
            dshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            dshTimer.Tick += delegate {
                if (state.ShouldClose()) {
                    dshTimer.Stop();
                    reader.PauseForDsh(DateTime.UtcNow);
                    Close();
                }
            };
            dshTimer.Start();
        }
    }
}
