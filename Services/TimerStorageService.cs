using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using WorkTimer.Models;

namespace WorkTimer.Services
{
    public class TimerStorageService
    {
        private readonly string _baseFolder;
        private readonly string _timersFolder;

        public TimerStorageService()
        {
            _baseFolder = AppContext.BaseDirectory;
            _timersFolder = Path.Combine(_baseFolder, "timers");
            Directory.CreateDirectory(_timersFolder);
        }

        public string TimersFolder => _timersFolder;

        private string GetBackupPath(string path) => path + ".bak";

        public string CreateNewTimerFile()
        {
            var fileName = $"timer_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            var fullPath = Path.Combine(_timersFolder, fileName);
            var data = new WorkTimerData();
            Save(fullPath, data);
            return fullPath;
        }

        public string? GetLatestTimerFile()
        {
            var files = Directory.GetFiles(_timersFolder, "*.json");
            if (files.Length == 0) return null;
            return files
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .First()
                .FullName;
        }

        public WorkTimerData Load(string path)
        {
            try
            {
                var json = File.ReadAllText(path);
                var data = JsonSerializer.Deserialize<WorkTimerData>(json);
                if (data == null) throw new Exception("Deserialisering misslyckades.");
                return data;
            }
            catch
            {
                var backupPath = GetBackupPath(path);
                if (File.Exists(backupPath))
                {
                    var json = File.ReadAllText(backupPath);
                    var data = JsonSerializer.Deserialize<WorkTimerData>(json);
                    if (data == null) throw new Exception("Backup-deserialisering misslyckades.");
                    return data;
                }
                throw;
            }
        }

        public void Save(string path, WorkTimerData data)
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            var tempPath = path + ".tmp";
            File.WriteAllText(tempPath, json);

            // Backup
            var backupPath = GetBackupPath(path);
            File.Copy(tempPath, backupPath, true);

            // Replace main file
            File.Copy(tempPath, path, true);
            File.Delete(tempPath);
        }
    }
}
