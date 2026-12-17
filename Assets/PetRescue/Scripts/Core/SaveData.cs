using System;
using UnityEngine;

namespace PetRescue
{
    [Serializable]
    public class SaveData
    {
#if UNITY_EDITOR
        public static string Key { get; set; } = "PetRescue.Save";
#else
        const string Key = "PetRescue.Save";
#endif

        public int unlocked = 1;
        public int[] stars = new int[LevelDatabase.Chapters.Length];
        public int[] rescued = new int[PetInfo.SpeciesCount];
        public bool bossDefeated;
        public int freeRuns;

        public static SaveData Load()
        {
            SaveData data = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("[PetRescue] Save is corrupt, starting over: " + e.Message); }
            }

            data ??= new SaveData();
            if (data.stars == null || data.stars.Length != LevelDatabase.Chapters.Length)
                Array.Resize(ref data.stars, LevelDatabase.Chapters.Length);
            if (data.rescued == null || data.rescued.Length != PetInfo.SpeciesCount)
                Array.Resize(ref data.rescued, PetInfo.SpeciesCount);
            data.unlocked = Mathf.Clamp(data.unlocked, 1, LevelDatabase.Chapters.Length + 1);
            return data;
        }

        public void Store()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public bool FreePlayUnlocked => unlocked > LevelDatabase.Chapters.Length;
    }
}
