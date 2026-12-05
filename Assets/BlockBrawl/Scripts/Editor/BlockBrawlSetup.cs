using UnityEditor;
using UnityEngine;

namespace BlockBrawl.EditorTools
{
    /// <summary>
    /// Creates the few material assets the game needs in a Resources folder, so the shaders
    /// (URP Lit with emission, Panoramic skybox) are included when you build the game.
    /// </summary>
    [InitializeOnLoad]
    public static class BlockBrawlSetup
    {
        const string Root = "Assets/BlockBrawl";
        const string Dir = Root + "/Resources";

        static BlockBrawlSetup() { EditorApplication.delayCall += Ensure; }

        [MenuItem("Block Brawl/Rebuild Materials")]
        public static void Ensure()
        {
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "BlockBrawl");
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder(Root, "Resources");

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(Dir + "/BB_Lit.mat") == null)
                    AssetDatabase.CreateAsset(new Material(lit), Dir + "/BB_Lit.mat");
                if (AssetDatabase.LoadAssetAtPath<Material>(Dir + "/BB_LitGlow.mat") == null)
                {
                    var m = new Material(lit);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.white);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    AssetDatabase.CreateAsset(m, Dir + "/BB_LitGlow.mat");
                }
            }
            else Debug.LogWarning("[Block Brawl] URP Lit shader not found. Create the project from the 'Universal 3D' template.");

            var sky = Shader.Find("Skybox/Panoramic");
            if (sky != null && AssetDatabase.LoadAssetAtPath<Material>(Dir + "/BB_Sky.mat") == null)
                AssetDatabase.CreateAsset(new Material(sky), Dir + "/BB_Sky.mat");

            AssetDatabase.SaveAssets();
        }
    }
}
