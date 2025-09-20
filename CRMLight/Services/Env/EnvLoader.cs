using System;
using System.Collections.Generic;
using System.IO;

namespace CRMLight.Services.Env;

public static class EnvLoader
{
    public static void LoadFromFiles(params string[] paths)
    {
        if (paths == null) return;
        foreach (var path in paths)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    LoadFile(path);
                }
            }
            catch (Exception ex)
            {
                // Best-effort; log and ignore malformed lines/files
                Console.Error.WriteLine($"EnvLoader: Failed to load env file '{path}': {ex.Message}");
            }
        }
    }

    private static void LoadFile(string path)
    {
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine?.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

            // Support KEY=VALUE and quotes
            var idx = line.IndexOf('=');
            if (idx <= 0) continue;
            var key = line[..idx].Trim();
            var value = line[(idx + 1)..].Trim();
            if ((value.StartsWith("\"") && value.EndsWith("\"")) || (value.StartsWith("'") && value.EndsWith("'")))
            {
                value = value[1..^1];
            }
            if (!string.IsNullOrWhiteSpace(key))
            {
                Environment.SetEnvironmentVariable(key, value, EnvironmentVariableTarget.Process);
            }
        }
    }
}

