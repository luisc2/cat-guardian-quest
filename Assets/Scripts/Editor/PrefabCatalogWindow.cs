// Assets/Scripts/Editor/PrefabCatalogWindow.cs
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.Networking;

namespace CatKeeper.Editor
{
    public class PrefabCatalogWindow : EditorWindow
    {
        private enum ModelCategory { All, Characters, Weapons, Props }

        private const string GATEWAY_URL = "https://ai.gateway.lovable.dev/v1/chat/completions";
        private const string PREF_KEY = "CK_LOVABLE_AI_GATEWAY_KEY";

        private DefaultAsset _targetFolder;
        private string _targetFolderPath = "Assets";
        private Vector2 _scrollPos;
        private ModelCategory _activeCategory = ModelCategory.All;
        private string _searchFilter = "";
        private SearchField _searchField;
        private string _apiKey = "";
        private bool _showApiConfig = false;

        private class CatalogItem
        {
            public GameObject Prefab;
            public string AssetPath;
            public string Name;
            public string Category;
            public Color CategoryColor;
            public Vector3 SizeInMeters;
            public bool IsSelected;
            public string AiExplanation = "";
            public bool IsAnalyzing = false;
        }

        private readonly List<CatalogItem> _items = new();

        [MenuItem("Tools/CatKeeper/Prefab Catalog", false, 120)]
        public static void OpenWindow()
        {
            var win = GetWindow<PrefabCatalogWindow>("Prefab Catalog");
            win.minSize = new Vector2(850, 640);
            win.Show();
        }

        private void OnEnable()
        {
            _searchField = new SearchField();
            _apiKey = EditorPrefs.GetString(PREF_KEY, "");
            ScanFolder();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);

            // 1. Configuração do AI Gateway
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _showApiConfig = EditorGUILayout.Foldout(_showApiConfig, "⚙ Configuração AI Gateway", true, EditorStyles.toolbarDropDown);
                GUILayout.FlexibleSpace();

                if (string.IsNullOrEmpty(_apiKey))
                {
                    GUILayout.Label("⚠️ API Key ausente", EditorStyles.miniLabel);
                }
            }

            if (_showApiConfig)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("AI Vision Categorization (Opcional)", EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    _apiKey = EditorGUILayout.PasswordField("LOVABLE_API_KEY", _apiKey);
                    if (EditorGUI.EndChangeCheck())
                    {
                        EditorPrefs.SetString(PREF_KEY, _apiKey);
                    }
                    EditorGUILayout.HelpBox("Use o botão de 'Analisar com IA' nos itens para usar Visão Computacional para identificar a categoria correta.", MessageType.Info);
                }
            }

            EditorGUILayout.Space(10);

            // 2. Folder Selection
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                _targetFolder = (DefaultAsset)EditorGUILayout.ObjectField("Pasta de Modelos", _targetFolder, typeof(DefaultAsset), false);
                if (EditorGUI.EndChangeCheck() && _targetFolder != null)
                {
                    _targetFolderPath = AssetDatabase.GetAssetPath(_targetFolder);
                    ScanFolder();
                }

                if (GUILayout.Button("🔄 Rescan", GUILayout.Width(80)))
                {
                    ScanFolder();
                }
            }

            EditorGUILayout.Space(6);

            // 3. Toolbar & Filters
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var filtered = GetFilteredItems();
                
                if (GUILayout.Toggle(_activeCategory == ModelCategory.All, $"Todos ({_items.Count})", EditorStyles.toolbarButton)) _activeCategory = ModelCategory.All;
                if (GUILayout.Toggle(_activeCategory == ModelCategory.Characters, $"🏃 Personagens ({_items.Count(i => i.Category == "PERSONAGEM")})", EditorStyles.toolbarButton)) _activeCategory = ModelCategory.Characters;
                if (GUILayout.Toggle(_activeCategory == ModelCategory.Weapons, $"🔫 Armas ({_items.Count(i => i.Category == "ARMA")})", EditorStyles.toolbarButton)) _activeCategory = ModelCategory.Weapons;
                if (GUILayout.Toggle(_activeCategory == ModelCategory.Props, $"📦 Objetos ({_items.Count(i => i.Category == "OBJETO")})", EditorStyles.toolbarButton)) _activeCategory = ModelCategory.Props;

                GUILayout.FlexibleSpace();

                _searchFilter = _searchField.OnToolbarGUI(_searchFilter);
            }

            // 4. Batch Actions
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Marcar Todos Visíveis", EditorStyles.miniButtonLeft))
                {
                    foreach (var item in GetFilteredItems()) item.IsSelected = true;
                }
                if (GUILayout.Button("Desmarcar Todos", EditorStyles.miniButtonRight))
                {
                    foreach (var item in _items) item.IsSelected = false;
                }
                
                GUILayout.FlexibleSpace();

                GUI.backgroundColor = new Color(0.2f, 0.8f, 0.4f);
                if (GUILayout.Button("Mover Selecionados para Categorias", EditorStyles.miniButton))
                {
                    MoveSelectedItems();
                }
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.Space(4);

            // 5. Grid View
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            DrawGrid(GetFilteredItems());
            EditorGUILayout.EndScrollView();
        }

        private void ScanFolder()
        {
            _items.Clear();
            if (string.IsNullOrEmpty(_targetFolderPath)) return;

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { _targetFolderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    var item = new CatalogItem
                    {
                        Prefab = prefab,
                        AssetPath = path,
                        Name = prefab.name
                    };

                    AnalyzeHeuristics(item);
                    _items.Add(item);
                }
            }
        }

        private void AnalyzeHeuristics(CatalogItem item)
        {
            Bounds bounds = new Bounds(item.Prefab.transform.position, Vector3.zero);
            Renderer[] renderers = item.Prefab.GetComponentsInChildren<Renderer>();
            
            bool hasSkinnedMesh = false;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                if (r is SkinnedMeshRenderer) hasSkinnedMesh = true;
            }
            
            item.SizeInMeters = bounds.size;
            
            Animator animator = item.Prefab.GetComponentInChildren<Animator>();
            bool isHumanoid = animator != null && animator.avatar != null && animator.avatar.isHuman;

            if (hasSkinnedMesh || isHumanoid)
            {
                item.Category = "PERSONAGEM";
                item.CategoryColor = new Color(0.2f, 1f, 0.2f); // Verde neon
            }
            else if (item.SizeInMeters.z > item.SizeInMeters.x * 2f && item.SizeInMeters.z > item.SizeInMeters.y * 1.5f && item.SizeInMeters.z < 2.5f)
            {
                // Alongado e tamanho portável
                item.Category = "ARMA";
                item.CategoryColor = new Color(0.1f, 0.8f, 1f); // Ciano neon
            }
            else
            {
                item.Category = "OBJETO";
                item.CategoryColor = new Color(1f, 0.8f, 0.1f); // Dourado
            }
        }

        private List<CatalogItem> GetFilteredItems()
        {
            return _items.Where(i => 
            {
                bool catMatch = _activeCategory == ModelCategory.All || 
                                (_activeCategory == ModelCategory.Characters && i.Category == "PERSONAGEM") ||
                                (_activeCategory == ModelCategory.Weapons && i.Category == "ARMA") ||
                                (_activeCategory == ModelCategory.Props && i.Category == "OBJETO");
                
                bool searchMatch = string.IsNullOrEmpty(_searchFilter) || i.Name.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0;
                
                return catMatch && searchMatch;
            }).ToList();
        }

        private void DrawGrid(List<CatalogItem> items)
        {
            float windowWidth = position.width - 20;
            float itemWidth = 200;
            int columns = Mathf.Max(1, Mathf.FloorToInt(windowWidth / itemWidth));
            
            int i = 0;
            EditorGUILayout.BeginHorizontal();
            foreach (var item in items)
            {
                DrawItemCard(item, itemWidth);
                
                i++;
                if (i % columns == 0)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawItemCard(CatalogItem item, float width)
        {
            GUIStyle cardStyle = new GUIStyle(EditorStyles.helpBox);
            if (item.IsSelected)
            {
                cardStyle.normal.background = Texture2D.whiteTexture;
                GUI.backgroundColor = new Color(0.2f, 0.4f, 0.6f, 0.3f);
            }

            using (new EditorGUILayout.VerticalScope(cardStyle, GUILayout.Width(width)))
            {
                GUI.backgroundColor = Color.white;
                
                using (new EditorGUILayout.HorizontalScope())
                {
                    item.IsSelected = EditorGUILayout.Toggle(item.IsSelected, GUILayout.Width(20));
                    EditorGUILayout.LabelField(item.Name, EditorStyles.boldLabel);
                }

                // 3D Preview
                Texture2D preview = AssetPreview.GetAssetPreview(item.Prefab);
                if (preview != null)
                {
                    GUILayout.Label(preview, GUILayout.Width(width - 15), GUILayout.Height(width - 15));
                }
                else
                {
                    GUILayout.Box("Carregando 3D...", GUILayout.Width(width - 15), GUILayout.Height(width - 15));
                }

                // Metrics
                EditorGUILayout.LabelField($"Dimensões: {item.SizeInMeters.x:F1}x{item.SizeInMeters.y:F1}x{item.SizeInMeters.z:F1}m", EditorStyles.miniLabel);

                // Category Tag
                GUI.contentColor = item.CategoryColor;
                EditorGUILayout.LabelField($"[{item.Category}]", EditorStyles.boldLabel);
                GUI.contentColor = Color.white;

                // AI AI
                if (!string.IsNullOrEmpty(item.AiExplanation))
                {
                    EditorGUILayout.HelpBox(item.AiExplanation, MessageType.None);
                }

                using (new EditorGUI.DisabledScope(item.IsAnalyzing || string.IsNullOrEmpty(_apiKey)))
                {
                    if (GUILayout.Button(item.IsAnalyzing ? "Analisando..." : "🤖 IA Analisar", EditorStyles.miniButton))
                    {
                        StartEditorCoroutine(AnalyzeWithAI(item));
                    }
                }
            }
        }

        private static void StartEditorCoroutine(IEnumerator routine)
        {
            EditorApplication.CallbackFunction updateCallback = null;
            updateCallback = () =>
            {
                if (!routine.MoveNext())
                {
                    EditorApplication.update -= updateCallback;
                }
            };
            EditorApplication.update += updateCallback;
        }

        private class EditorWaitForSeconds : IEnumerator
        {
            private float _endTime;
            public EditorWaitForSeconds(float seconds) { _endTime = (float)EditorApplication.timeSinceStartup + seconds; }
            public object Current => null;
            public bool MoveNext() => (float)EditorApplication.timeSinceStartup < _endTime;
            public void Reset() { }
        }

        private IEnumerator AnalyzeWithAI(CatalogItem item)
        {
            item.IsAnalyzing = true;
            Repaint();

            Texture2D tex = AssetPreview.GetAssetPreview(item.Prefab);
            if (tex == null)
            {
                item.AiExplanation = "Erro: Preview não gerado.";
                item.IsAnalyzing = false;
                yield break;
            }

            // Await preview generation safely (might be null if Unity is still rendering it)
            int attempts = 0;
            while (tex == null && attempts < 10)
            {
                yield return new EditorWaitForSeconds(0.2f);
                tex = AssetPreview.GetAssetPreview(item.Prefab);
                attempts++;
            }

            if (tex == null)
            {
                 item.AiExplanation = "Falha ao gerar preview 3D.";
                 item.IsAnalyzing = false;
                 yield break;
            }

            byte[] imageBytes = tex.EncodeToPNG();
            string base64Image = Convert.ToBase64String(imageBytes);

            string jsonPayload = $@"
            {{
                ""model"": ""openai/gpt-6-astra"",
                ""reasoning_effort"": ""low"",
                ""messages"": [
                    {{
                        ""role"": ""user"",
                        ""content"": [
                            {{ ""type"": ""text"", ""text"": ""Analise este modelo 3D. Diga se é um PERSONAGEM, ARMA ou OBJETO. Responda APENAS com a categoria, seguida de um traço e uma breve justificativa visual. Ex: 'ARMA - É um rifle longo com coronha e cano.'"" }},
                            {{ ""type"": ""image_url"", ""image_url"": {{ ""url"": ""data:image/png;base64,{base64Image}"" }} }}
                        ]
                    }}
                ]
            }}";

            UnityWebRequest request = new UnityWebRequest(GATEWAY_URL, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {_apiKey}");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string jsonResponse = request.downloadHandler.text;
                    // Simple parsing for completion
                    int contentIndex = jsonResponse.IndexOf("\"content\":\"");
                    if (contentIndex != -1)
                    {
                        int start = contentIndex + 11;
                        int end = jsonResponse.IndexOf("\"", start);
                        if (end != -1)
                        {
                            string aiResult = jsonResponse.Substring(start, end - start);
                            aiResult = aiResult.Replace("\\n", "\n").Replace("\\\"", "\"");
                            item.AiExplanation = "🤖 " + aiResult;
                            
                            if (aiResult.StartsWith("PERSONAGEM")) { item.Category = "PERSONAGEM"; item.CategoryColor = new Color(0.2f, 1f, 0.2f); }
                            else if (aiResult.StartsWith("ARMA")) { item.Category = "ARMA"; item.CategoryColor = new Color(0.1f, 0.8f, 1f); }
                            else if (aiResult.StartsWith("OBJETO")) { item.Category = "OBJETO"; item.CategoryColor = new Color(1f, 0.8f, 0.1f); }
                        }
                    }
                }
                catch (Exception e)
                {
                    item.AiExplanation = "Erro no Parse AI: " + e.Message;
                }
            }
            else
            {
                item.AiExplanation = "Erro de Conexão AI: " + request.error;
            }

            item.IsAnalyzing = false;
            Repaint();
        }

        private void MoveSelectedItems()
        {
            var selected = _items.Where(i => i.IsSelected).ToList();
            if (selected.Count == 0) return;

            string msg = $"Deseja mover {selected.Count} prefabs para suas respectivas pastas?\n\n" +
                         "• PERSONAGEM -> Assets/Prefabs/Characters\n" +
                         "• ARMA -> Assets/Prefabs/Weapons\n" +
                         "• OBJETO -> Assets/Prefabs/Props";
                         
            if (EditorUtility.DisplayDialog("Organizar Prefabs", msg, "Mover", "Cancelar"))
            {
                EnsureDirectory("Assets/Prefabs/Characters");
                EnsureDirectory("Assets/Prefabs/Weapons");
                EnsureDirectory("Assets/Prefabs/Props");

                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var item in selected)
                    {
                        string targetDir = "Assets/Prefabs/Props";
                        if (item.Category == "PERSONAGEM") targetDir = "Assets/Prefabs/Characters";
                        else if (item.Category == "ARMA") targetDir = "Assets/Prefabs/Weapons";

                        string newPath = targetDir + "/" + item.Name + ".prefab";
                        
                        if (item.AssetPath != newPath)
                        {
                            string err = AssetDatabase.MoveAsset(item.AssetPath, newPath);
                            if (!string.IsNullOrEmpty(err)) Debug.LogError($"Erro ao mover {item.Name}: {err}");
                        }
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                    AssetDatabase.Refresh();
                    ScanFolder();
                }
            }
        }

        private void EnsureDirectory(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string[] parts = path.Split('/');
                string curr = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = curr + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                    {
                        AssetDatabase.CreateFolder(curr, parts[i]);
                    }
                    curr = next;
                }
            }
        }
    }
}
#endif
