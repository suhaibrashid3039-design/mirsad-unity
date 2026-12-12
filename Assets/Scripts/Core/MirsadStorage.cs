using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MirsadUnity.Core
{
    public class MirsadStorage
    {
        private readonly string _dbDir;
        private readonly string _backupDir;
        private readonly string _indexPath;

        public MirsadProject CurrentProject { get; private set; }
        public ProjectIndexFile Index { get; private set; } = new ProjectIndexFile();
        public bool IsDirty { get; private set; }
        private float _lastDirtyTime;

        public event Action OnProjectChanged;
        public event Action OnIndexChanged;

        public MirsadStorage()
        {
            _dbDir = Path.Combine(Application.persistentDataPath, "mirsad_db");
            _backupDir = Path.Combine(_dbDir, "backups");
            _indexPath = Path.Combine(_dbDir, "index.json");
            Directory.CreateDirectory(_dbDir);
            Directory.CreateDirectory(_backupDir);
            LoadIndex();
        }

        private string ProjPath(string id) => Path.Combine(_dbDir, "proj_" + id + ".json");

        private bool AtomicWrite(string path, string content)
        {
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, content);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[MirsadStorage] AtomicWrite failed: " + ex.Message);
                return false;
            }
        }

        private void LoadIndex()
        {
            if (File.Exists(_indexPath))
            {
                try
                {
                    Index = JsonUtility.FromJson<ProjectIndexFile>(File.ReadAllText(_indexPath)) ?? new ProjectIndexFile();
                }
                catch
                {
                    Index = new ProjectIndexFile();
                }
            }
        }

        private void SaveIndex()
        {
            AtomicWrite(_indexPath, JsonUtility.ToJson(Index, true));
            OnIndexChanged?.Invoke();
        }

        private void UpsertIndex(MirsadProject p)
        {
            var entry = new ProjectIndexItem
            {
                id = p.id,
                name = p.name,
                region = p.region,
                updatedAt = p.updatedAt,
                elementsCount = p.elements.Count,
                indicatorsCount = p.indicators.Count
            };
            int idx = Index.projects.FindIndex(x => x.id == p.id);
            if (idx >= 0) Index.projects[idx] = entry;
            else Index.projects.Insert(0, entry);
            SaveIndex();
        }

        public MirsadProject CreateProject(string name, string desc = "", string region = "")
        {
            CurrentProject = MirsadModels.CreateBlankProject(name, desc, region);
            SaveCurrent("Created project");
            return CurrentProject;
        }

        public MirsadProject CreateFromTemplate(string templateId)
        {
            CurrentProject = MirsadModels.CreateTemplateProject(templateId);
            SaveCurrent("Created from template: " + templateId);
            return CurrentProject;
        }

        public bool OpenProject(string id)
        {
            string path = ProjPath(id);
            if (!File.Exists(path)) return false;
            try
            {
                CurrentProject = JsonUtility.FromJson<MirsadProject>(File.ReadAllText(path));
                IsDirty = false;
                OnProjectChanged?.Invoke();
                return CurrentProject != null;
            }
            catch
            {
                return false;
            }
        }

        public void DeleteProject(string id)
        {
            string path = ProjPath(id);
            if (File.Exists(path)) File.Delete(path);
            Index.projects.RemoveAll(x => x.id == id);
            SaveIndex();
            if (CurrentProject != null && CurrentProject.id == id)
            {
                CurrentProject = null;
                IsDirty = false;
                OnProjectChanged?.Invoke();
            }
        }

        public void MarkDirty(string reason = "")
        {
            if (CurrentProject == null) return;
            IsDirty = true;
            _lastDirtyTime = Time.realtimeSinceStartup;
            CurrentProject.updatedAt = MirsadModels.NowIso();
            if (!string.IsNullOrEmpty(reason))
            {
                CurrentProject.changelog.Insert(0, CurrentProject.updatedAt + " | " + reason);
                if (CurrentProject.changelog.Count > 80) CurrentProject.changelog.RemoveAt(80);
            }
            OnProjectChanged?.Invoke();
        }

        public void TickAutosave()
        {
            if (IsDirty && (Time.realtimeSinceStartup - _lastDirtyTime) >= 1.5f)
                SaveCurrent("");
        }

        public bool SaveCurrent(string reason = "")
        {
            if (CurrentProject == null) return false;
            CurrentProject.updatedAt = MirsadModels.NowIso();
            if (!string.IsNullOrEmpty(reason))
                CurrentProject.changelog.Insert(0, CurrentProject.updatedAt + " | " + reason);
            bool ok = AtomicWrite(ProjPath(CurrentProject.id), JsonUtility.ToJson(CurrentProject, true));
            if (ok)
            {
                IsDirty = false;
                UpsertIndex(CurrentProject);
            }
            return ok;
        }

        public string CreateBackup()
        {
            if (CurrentProject == null) return "";
            string bp = Path.Combine(_backupDir, "backup_" + CurrentProject.id + "_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + ".json");
            if (AtomicWrite(bp, JsonUtility.ToJson(CurrentProject, true)))
            {
                Index.lastBackupAt = MirsadModels.NowIso();
                SaveIndex();
                return bp;
            }
            return "";
        }

        public float GetDatabaseSizeKb()
        {
            long bytes = 0;
            foreach (string f in Directory.GetFiles(_dbDir, "*.json"))
                bytes += new FileInfo(f).Length;
            return bytes / 1024f;
        }
    }
}