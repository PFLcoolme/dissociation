using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Dissociation.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public string lastScene = "Title";
        public List<string> completedPuzzles = new List<string>();
        public float totalPlaySeconds;
        public string savedAtUtc;
    }

    /// <summary>
    /// 本地存档服务。首发单机，不依赖账号与服务器。
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        public static SaveService Instance { get; private set; }

        public SaveData Data { get; private set; } = new SaveData();

        private string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Save load failed: {exception.Message}");
                Data = new SaveData();
            }
        }

        public void Save()
        {
            try
            {
                Data.savedAtUtc = DateTime.UtcNow.ToString("o");
                File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Save write failed: {exception.Message}");
            }
        }
    }
}
