using System;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace WirelessCharge
{
    /// <summary>Настройки в %APPDATA%\WirelessCharge\settings.ini и автозапуск через HKCU\...\Run.</summary>
    public sealed class AppSettings
    {
        public bool Pinned = true;
        public bool AutoStart;

        static string FolderPath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(appData)) appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(appData, "WirelessCharge");
            }
        }

        public static string SettingsPath { get { return Path.Combine(FolderPath, "settings.ini"); } }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                    foreach (string raw in lines)
                    {
                        string line = raw == null ? "" : raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();
                        if (k == "pinned") s.Pinned = ParseBool(v, true);
                    }
                }
            }
            catch { }
            s.AutoStart = IsAutoStartEnabled();
            return s;
        }

        public static void Save(AppSettings s)
        {
            try
            {
                Directory.CreateDirectory(FolderPath);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# WirelessCharge settings");
                sb.AppendLine("pinned=" + (s.Pinned ? "1" : "0"));
                File.WriteAllText(SettingsPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        static bool ParseBool(string v, bool fallback)
        {
            if (string.IsNullOrEmpty(v)) return fallback;
            v = v.Trim().ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on" || v == "да") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off" || v == "нет") return false;
            return fallback;
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "WirelessCharge";

        public static string ExecutablePath
        {
            get
            {
                try
                {
                    string path = Assembly.GetEntryAssembly().Location;
                    if (!string.IsNullOrEmpty(path)) return path;
                }
                catch { }
                try { return System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName; }
                catch { return ""; }
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    object v = key.GetValue(RunValue);
                    return v != null && v.ToString().IndexOf("WirelessCharge", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static bool SetAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return false;
                    if (enabled)
                    {
                        string exe = ExecutablePath;
                        if (string.IsNullOrEmpty(exe)) return false;
                        key.SetValue(RunValue, "\"" + exe + "\" --autostart", RegistryValueKind.String);
                    }
                    else
                    {
                        if (key.GetValue(RunValue) != null) key.DeleteValue(RunValue, false);
                    }
                }
                return IsAutoStartEnabled() == enabled;
            }
            catch { return false; }
        }
    }
}
