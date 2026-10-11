#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

namespace CatKeeper.Editor
{
    /// <summary>
    /// Gera Font Assets TMP para as fontes Unicode/Emoji e as configura como fallback global.
    /// Tools > CatKeeper > Setup Unicode Fonts
    /// </summary>
    public static class TMPFontSetup
    {
        private const string SymbolFontPath  = "Assets/Fonts/SegoeUISymbol.ttf";
        private const string EmojiFontPath   = "Assets/Fonts/SegoeUIEmoji.ttf";
        private const string UnicodeFontPath = "Assets/Fonts/ArialUnicode.ttf";

        private const string SymbolSDFOut  = "Assets/Fonts/SegoeUISymbol SDF.asset";
        private const string EmojiSDFOut   = "Assets/Fonts/SegoeUIEmoji SDF.asset";
        private const string UnicodeSDFOut = "Assets/Fonts/ArialUnicode SDF.asset";

        // Caracteres críticos do CatKeeper (hex codepoints)
        // ⚛ U+269B, ◇ U+25C7, ◆ U+25C6, 🐾 U+1F43E, 🌊 U+1F30A, 🎯 U+1F3AF, ⏱ U+23F1, ⬡ U+2B21
        private const string UNICODE_RANGE = "0x20-0x7E,0x25A0-0x25FF,0x2600-0x27BF,0x269B,0x23F1,0x2B21";

        [MenuItem("Tools/CatKeeper/Setup Unicode Fonts")]
        public static void SetupFonts()
        {
            AssetDatabase.Refresh();

            TMP_FontAsset symbolSDF  = GetOrCreateSDF(SymbolFontPath,  SymbolSDFOut,  18);
            TMP_FontAsset unicodeSDF = GetOrCreateSDF(UnicodeFontPath, UnicodeSDFOut, 18);
            TMP_FontAsset emojiSDF   = GetOrCreateSDF(EmojiFontPath,   EmojiSDFOut,   18);

            if (symbolSDF == null || unicodeSDF == null)
            {
                Debug.LogError("[CatKeeper] Falha ao gerar Font Assets. Verifique se as fontes estão na pasta Assets/Fonts/");
                return;
            }

            // Configura fallback no asset do Segoe Symbol: Unicode como sub-fallback
            if (unicodeSDF != null && !symbolSDF.fallbackFontAssetTable.Contains(unicodeSDF))
                symbolSDF.fallbackFontAssetTable.Add(unicodeSDF);

            if (emojiSDF != null && !symbolSDF.fallbackFontAssetTable.Contains(emojiSDF))
                symbolSDF.fallbackFontAssetTable.Add(emojiSDF);

            EditorUtility.SetDirty(symbolSDF);
            AssetDatabase.SaveAssets();

            // Injeta no TMP Settings global como fallback de todo o projeto
            TMP_Settings settings = TMP_Settings.instance;
            if (settings == null)
            {
                Debug.LogWarning("[CatKeeper] TMP Settings não encontrado. Configure manualmente o fallback.");
                return;
            }

            SerializedObject so = new SerializedObject(settings);

            // Fallback list global
            SerializedProperty fallbacksProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbacksProp != null && fallbacksProp.isArray)
            {
                // Evita duplicatas
                bool hasSymbol  = false;
                bool hasUnicode = false;
                for (int i = 0; i < fallbacksProp.arraySize; i++)
                {
                    var elem = fallbacksProp.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (elem == symbolSDF)  hasSymbol  = true;
                    if (elem == unicodeSDF) hasUnicode = true;
                }

                if (!hasSymbol)
                {
                    fallbacksProp.arraySize++;
                    fallbacksProp.GetArrayElementAtIndex(fallbacksProp.arraySize - 1).objectReferenceValue = symbolSDF;
                }
                if (!hasUnicode)
                {
                    fallbacksProp.arraySize++;
                    fallbacksProp.GetArrayElementAtIndex(fallbacksProp.arraySize - 1).objectReferenceValue = unicodeSDF;
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();

                Debug.Log("<color=#00e5ff>[CatKeeper]</color> Fontes Unicode/Emoji configuradas como fallback global no TMP Settings! ⚛ ◇ ◆ ✔");
            }
            else
            {
                Debug.LogWarning("[CatKeeper] Propriedade 'm_fallbackFontAssets' não encontrada no TMP Settings. Adicione manualmente no Inspector.");
            }
        }

        private static TMP_FontAsset GetOrCreateSDF(string fontPath, string outputPath, int samplingSize)
        {
            // Reusa se já existir
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputPath);
            if (existing != null)
            {
                Debug.Log($"[CatKeeper] Reutilizando: {outputPath}");
                return existing;
            }

            Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogError($"[CatKeeper] Fonte não encontrada: {fontPath}");
                return null;
            }

            // Cria o SDF Asset via API do TMP
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                samplingSize,
                5,    // padding
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024, // atlas width
                1024  // atlas height
            );

            if (fontAsset == null)
            {
                Debug.LogError($"[CatKeeper] Falha ao criar SDF Asset para: {fontPath}");
                return null;
            }

            fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(outputPath);
            AssetDatabase.CreateAsset(fontAsset, outputPath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[CatKeeper] Font Asset criado: {outputPath}");
            return fontAsset;
        }
    }
}
#endif
