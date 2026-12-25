using UnityEditor;
using UnityEngine;
using HazeBuster.Upgrades;

namespace HazeBuster.Editor
{
    /// <summary>
    /// Creates the five rank style assets (Common to Legendary) and the library that holds them:
    ///   Assets/Resources/UpgradeRanks/Rank_Common.asset ... Rank_Legendary.asset
    ///   Assets/Resources/HazeBusterUpgradeRanks.asset
    /// Each rank is its own asset, so you can restyle one rank (colours, sprites, glow, decoration prefab,
    /// odds, strength) without touching the others. Existing assets are never overwritten.
    /// Runs by itself when the library is missing, and can be run by hand from HazeBuster > Create Upgrade Rank Assets.
    /// </summary>
    [InitializeOnLoad]
    public static class UpgradeRankAssetTool
    {
        private const string Folder = "Assets/Resources/UpgradeRanks";
        private const string LibraryPath = "Assets/Resources/HazeBusterUpgradeRanks.asset";

        static UpgradeRankAssetTool()
        {
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.LoadAssetAtPath<UpgradeRankLibrary>(LibraryPath) == null)
                {
                    CreateAssets();
                }
            };
        }

        [MenuItem("HazeBuster/Create Upgrade Rank Assets")]
        public static void CreateAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "UpgradeRanks");
            }

            UpgradeRankLibrary library = AssetDatabase.LoadAssetAtPath<UpgradeRankLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<UpgradeRankLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.common = GetOrCreateStyle(UpgradeRank.Common);
            library.uncommon = GetOrCreateStyle(UpgradeRank.Uncommon);
            library.rare = GetOrCreateStyle(UpgradeRank.Rare);
            library.epic = GetOrCreateStyle(UpgradeRank.Epic);
            library.legendary = GetOrCreateStyle(UpgradeRank.Legendary);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[HAZEBUSTER] Upgrade rank assets are ready in " + Folder);
        }

        private static UpgradeRankStyle GetOrCreateStyle(UpgradeRank rank)
        {
            string path = Folder + "/Rank_" + rank + ".asset";
            UpgradeRankStyle style = AssetDatabase.LoadAssetAtPath<UpgradeRankStyle>(path);
            if (style == null)
            {
                style = UpgradeRankStyle.CreateDefault(rank);
                AssetDatabase.CreateAsset(style, path);
            }
            return style;
        }
    }
}
