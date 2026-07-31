using System.Collections.Generic;
using UnityEngine;

namespace MinigamePlatform.Core.SceneLoading
{
    /// <summary>
    /// Maps backend mapTypeIds (e.g., "hs-village-v1", "hs-warehouse-v1")
    /// to local Unity scene names (e.g., "HideSeek_Village", "HideSeek_Warehouse").
    /// Fallback logic defaults to "HideSeek_Village" if an unrecognized mapTypeId is passed.
    /// </summary>
    public class MapSceneResolver
    {
        private readonly Dictionary<string, string> mapToSceneTable = new Dictionary<string, string>
        {
            { "hs-village-v1",   "HideSeek_Village" },
            { "hs-warehouse-v1", "HideSeek_Warehouse" },
            { "hs-forest-v1",    "HideSeek_Forest" }
        };

        public MapSceneResolver() { }

        public MapSceneResolver(Dictionary<string, string> customMappings)
        {
            if (customMappings != null)
            {
                foreach (var kvp in customMappings)
                {
                    mapToSceneTable[kvp.Key] = kvp.Value;
                }
            }
        }

        public string ResolveSceneName(string mapTypeId)
        {
            if (string.IsNullOrEmpty(mapTypeId))
            {
                Debug.LogWarning("[MapSceneResolver] Null or empty mapTypeId provided — falling back to default scene.");
                return "HideSeek_Village";
            }

            if (mapToSceneTable.TryGetValue(mapTypeId, out string sceneName))
            {
                return sceneName;
            }

            Debug.LogWarning($"[MapSceneResolver] Unrecognized mapTypeId '{mapTypeId}' — falling back to 'HideSeek_Village'.");
            return "HideSeek_Village";
        }
    }
}
