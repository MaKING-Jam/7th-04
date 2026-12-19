using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 한글 폰트(갈무리) 설정]
/// Assets/Fonts/Galmuri 의 ttf로 Dynamic TMP 폰트 에셋을 만들고(굵게 포함) TMP 기본 폰트로 지정한다.
/// 이후 새로 만드는 TMP 텍스트는 모두 갈무리로 나온다.
/// </summary>
public static class KoreanFontSetup
{
    private const string Folder = "Assets/Fonts/Galmuri/";
    private const int SamplingPointSize = 48; // 원래 크기(12)의 배수
    private const int Padding = 5;

    [MenuItem("Tools/요리왕/한글 폰트(갈무리) 설정")]
    public static void Setup()
    {
        TMP_FontAsset regular = CreateOrLoad("Galmuri11");
        TMP_FontAsset bold = CreateOrLoad("Galmuri11-Bold");
        if (regular == null) return;

        if (bold != null)
        {
            TMP_FontWeightPair[] table = regular.fontWeightTable;
            table[7].regularTypeface = bold; // 700 = Bold
            EditorUtility.SetDirty(regular);
        }

        var settings = new SerializedObject(TMP_Settings.instance);
        settings.FindProperty("m_defaultFontAsset").objectReferenceValue = regular;
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);

        AssetDatabase.SaveAssets();
        Debug.Log("[한글 폰트] Galmuri11 SDF를 TMP 기본 폰트로 지정했습니다. 기존 씬은 Tools > 요리왕 메뉴로 다시 만들면 적용됩니다.");
    }

    private static TMP_FontAsset CreateOrLoad(string fileName)
    {
        string assetPath = Folder + fileName + " SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(Folder + fileName + ".ttf");
        if (font == null)
        {
            Debug.LogError($"[한글 폰트] {Folder}{fileName}.ttf 가 없습니다.");
            return null;
        }

        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, Padding,
            GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        asset.name = fileName + " SDF";
        AssetDatabase.CreateAsset(asset, assetPath);

        asset.atlasTextures[0].name = fileName + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = fileName + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }
}
