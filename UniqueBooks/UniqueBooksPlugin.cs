using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Wish;

namespace UniqueBooks
{
    public static class PluginInformation
    {
        public const string ID = "com.eisen.uniquebooks";
        public const string NAME = "Unique Books";
        public const string VERSION = "1.0.1";
    }

    [BepInPlugin(PluginInformation.ID, PluginInformation.NAME, PluginInformation.VERSION)]
    public class UniqueBooksPlugin : BaseUnityPlugin
    {
        public static ManualLogSource logger;

        private void Awake()
        {
            logger = this.Logger;
            try
            {
                Logger.LogInfo($"Patching '{PluginInformation.NAME}' plugin, Id: '{PluginInformation.ID}', Version: '{PluginInformation.VERSION}'");
                Harmony harmony = new Harmony(PluginInformation.ID);
                harmony.PatchAll();
            }
            catch (Exception e)
            {
                logger.LogError("UniqueBooks plugin failed to patch:\n" + e.ToString());
            }
        }

        [HarmonyPatch(typeof(MineGenerator2))]
        [HarmonyPatch("AttemptToDropBook")]
        public static class MineGenerator2_Patch
        {

            private const float _baseBookDropRate = 0.0025f; // 0.25%

#if X1
            public static float BookDropRate = _baseBookDropRate;
#elif X2
            public static float BookDropRate = _baseBookDropRate * 2f;
#elif X4
            public static float BookDropRate = _baseBookDropRate * 4f;
#elif X8
            public static float BookDropRate = _baseBookDropRate * 8f;
#endif

            [HarmonyPrefix]
            public static bool AttemptToDropBookPrefix(MineGenerator2 __instance, Vector3 position)
            {
                try
                {
                    UniqueBooksPlugin.logger.LogInfo($"Prefix running");
                    if (__instance.canDropBook && SceneSettingsManager.Instance.sceneDictionary[ScenePortalManager.ActiveSceneIndex].mapType == MapType.Mine && Utilities.Chance(BookDropRate))
                    {
                        UniqueBooksPlugin.logger.LogInfo($"AttemptToDropBookPrefix activated. BookDropChance = {BookDropRate}");

                        // We use reflection to get private field containing list of books that can drop in this mine
                        var bookDropField = AccessTools.Field(typeof(MineGenerator2), "_bookDrop");
                        List<ItemData> possibleBookDrop = new List<ItemData>((List<ItemData>)bookDropField.GetValue(__instance));

                        UniqueBooksPlugin.logger.LogInfo($"Possible Drops: " + string.Join(", ", possibleBookDrop.Select(i => i.id.ToString())));

                        // Don't drop books already in inventory
                        foreach (var slotItemData in Player.Instance.Inventory.Items.Where(slotItemData => slotItemData.item != null && slotItemData.amount > 0))
                        {
                            int itemId = slotItemData.id;
                            possibleBookDrop.RemoveAll(item => item.id == itemId);

                            UniqueBooksPlugin.logger.LogInfo($"Found item id '{itemId}' in inventory");
                        }

                        UniqueBooksPlugin.logger.LogInfo($"Possible Drops after removing: " + string.Join(", ", possibleBookDrop.Select(i => i.id.ToString())));

                        if (possibleBookDrop.Count > 0)
                        {
                            int num = UnityEngine.Random.Range(0, possibleBookDrop.Count);
                            int bookIdToSpawn = possibleBookDrop[num].id;
                            UniqueBooksPlugin.logger.LogInfo($"Dropping Book. num: '{num}', bookid: '{bookIdToSpawn}'");

                            Pickup.Spawn(position.x, position.y, position.z, bookIdToSpawn, 1, homeIn: false, 1f);
                        }
                    }
                    return false;
                }
                catch (Exception e)
                {
                    logger.LogError("UniqueBooks Plugin exception on AttemptToDropBookPrefix:\n" + e.ToString());
                    return true;
                }
            }


            // Original code below for reference

            //public void AttemptToDropBook(Vector3 position)
            //{
            //    if (canDropBook && SceneSettingsManager.Instance.sceneDictionary[ScenePortalManager.ActiveSceneIndex].mapType == MapType.Mine && Utilities.Chance(0.0025f))
            //    {
            //        SpawnBook(position);
            //    }
            //}

            //public void SpawnBook(Vector3 position)
            //{
            //    int num = UnityEngine.Random.Range(0, _bookDrop.Count);
            //    if (!GameSave.CurrentCharacter.Encylopdeia.ContainsKey((short)num) || !Utilities.Chance(0.6666f))
            //    {
            //        Pickup.Spawn(position.x, position.y, position.z, _bookDrop[num].id, 1, homeIn: false, 1f);
            //    }
            //}
        }
    }
}
