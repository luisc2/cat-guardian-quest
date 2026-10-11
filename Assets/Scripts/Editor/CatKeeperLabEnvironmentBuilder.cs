using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatKeeper.Editor
{
    public static class CatKeeperLabEnvironmentBuilder
    {
        private const string TexPath = "Assets/Textures/Lab/";
        private const string MatPath = "Assets/Materials/Lab/";

        [MenuItem("CatKeeper/Build Abandoned Lab Environment", priority = 10)]
        public static void BuildFullLab()
        {
            EnsureDirectories();
            GenerateTextures();
            CreateMaterials();
            AssembleLabScene();
            ConfigurePostProcessing();

            Debug.Log("[CatKeeperLabEnvironmentBuilder] Cenário de Laboratório Abandonado Pós-Colapso construído com sucesso!");
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder("Assets/Textures/Lab")) AssetDatabase.CreateFolder("Assets/Textures", "Lab");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Lab")) AssetDatabase.CreateFolder("Assets/Materials", "Lab");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 1. TEXTURE GENERATION (Procedural PBR Maps)
        // ══════════════════════════════════════════════════════════════════════════
        private static void GenerateTextures()
        {
            GenerateFloorTextures();
            GenerateWallTextures();
            GenerateServerTextures();
            GenerateConsoleTextures();
            GenerateHazardStripeTexture();
            GenerateGlassTexture();
            AssetDatabase.Refresh();
        }

        private static void GenerateFloorTextures()
        {
            int size = 1024;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D mask = new Texture2D(size, size, TextureFormat.RGBA32, true);

            float[,] heightMap = new float[size, size];
            int tileSize = size / 4;
            int seamWidth = 14;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int localX = x % tileSize;
                    int localY = y % tileSize;
                    bool isSeam = localX < seamWidth || localY < seamWidth || localX >= tileSize - seamWidth || localY >= tileSize - seamWidth;

                    bool isRivet = false;
                    int rDist = 26;
                    if ((Mathf.Abs(localX - rDist) <= 4 && Mathf.Abs(localY - rDist) <= 4) ||
                        (Mathf.Abs(localX - (tileSize - rDist)) <= 4 && Mathf.Abs(localY - rDist) <= 4) ||
                        (Mathf.Abs(localX - rDist) <= 4 && Mathf.Abs(localY - (tileSize - rDist)) <= 4) ||
                        (Mathf.Abs(localX - (tileSize - rDist)) <= 4 && Mathf.Abs(localY - (tileSize - rDist)) <= 4))
                    {
                        isRivet = true;
                    }

                    bool isGrate = false;
                    if (!isSeam && localX > 40 && localX < tileSize - 40 && localY > 40 && localY < tileSize - 40)
                    {
                        int gX = localX % 16;
                        int gY = localY % 16;
                        if ((gX == gY || gX == 16 - gY) && (gX % 2 == 0)) isGrate = true;
                    }

                    float height = 0.5f;
                    Color col;
                    float metallic = 0.5f;
                    float smoothness = 0.38f;
                    float ao = 1.0f;

                    if (isRivet)
                    {
                        height = 0.85f;
                        col = new Color(0.42f, 0.44f, 0.48f);
                        metallic = 0.88f;
                        smoothness = 0.72f;
                    }
                    else if (isSeam)
                    {
                        height = 0.12f;
                        col = new Color(0.08f, 0.08f, 0.10f);
                        metallic = 0.7f;
                        smoothness = 0.2f;
                        ao = 0.25f;
                    }
                    else if (isGrate)
                    {
                        height = 0.35f;
                        col = new Color(0.14f, 0.15f, 0.17f);
                        metallic = 0.82f;
                        smoothness = 0.45f;
                        ao = 0.6f;
                    }
                    else
                    {
                        float noise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.06f;
                        float baseGrey = 0.22f + noise;
                        col = new Color(baseGrey * 0.95f, baseGrey, baseGrey * 1.05f);
                        metallic = 0.55f;
                        smoothness = 0.42f;
                        height = 0.52f;
                    }

                    // Scratches and stains
                    float grime = Mathf.PerlinNoise(x * 0.015f + 100f, y * 0.015f + 100f);
                    if (grime > 0.65f)
                    {
                        col *= Mathf.Lerp(1f, 0.55f, (grime - 0.65f) * 2.8f);
                        smoothness *= 0.5f;
                    }

                    heightMap[x, y] = height;
                    albedo.SetPixel(x, y, col);
                    mask.SetPixel(x, y, new Color(metallic, ao, 0f, smoothness));
                }
            }

            // Normal map generation (Sobel filter)
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int xL = (x - 1 + size) % size;
                    int xR = (x + 1) % size;
                    int yD = (y - 1 + size) % size;
                    int yU = (y + 1) % size;

                    float dX = (heightMap[xR, y] - heightMap[xL, y]) * 4.0f;
                    float dY = (heightMap[x, yU] - heightMap[x, yD]) * 4.0f;
                    Vector3 n = new Vector3(-dX, -dY, 1f).normalized;

                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            SaveTexture(albedo, TexPath + "T_Lab_Floor_Albedo.png", false);
            SaveTexture(normal, TexPath + "T_Lab_Floor_Normal.png", true);
            SaveTexture(mask, TexPath + "T_Lab_Floor_Mask.png", false);
        }

        private static void GenerateWallTextures()
        {
            int size = 1024;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D mask = new Texture2D(size, size, TextureFormat.RGBA32, true);

            float[,] heightMap = new float[size, size];
            int panelW = size / 2;
            int panelH = size / 2;
            int seam = 12;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int lx = x % panelW;
                    int ly = y % panelH;

                    bool isBorder = lx < seam || ly < seam || lx >= panelW - seam || ly >= panelH - seam;
                    bool isBelt = (ly > panelH / 2 - 20 && ly < panelH / 2 + 20);

                    float height = 0.5f;
                    Color col;
                    float metallic = 0.4f;
                    float smoothness = 0.32f;
                    float ao = 1.0f;

                    if (isBorder)
                    {
                        col = new Color(0.06f, 0.06f, 0.08f);
                        metallic = 0.6f;
                        smoothness = 0.2f;
                        height = 0.15f;
                        ao = 0.3f;
                    }
                    else if (isBelt)
                    {
                        col = new Color(0.20f, 0.22f, 0.25f);
                        metallic = 0.75f;
                        smoothness = 0.62f;
                        height = 0.68f;
                    }
                    else
                    {
                        float wNoise = Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.05f;
                        float baseGrey = 0.15f + wNoise;
                        col = new Color(baseGrey * 0.94f, baseGrey, baseGrey * 1.08f);
                        metallic = 0.48f;
                        smoothness = 0.35f;
                        height = 0.48f;
                    }

                    heightMap[x, y] = height;
                    albedo.SetPixel(x, y, col);
                    mask.SetPixel(x, y, new Color(metallic, ao, 0f, smoothness));
                }
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int xL = (x - 1 + size) % size;
                    int xR = (x + 1) % size;
                    int yD = (y - 1 + size) % size;
                    int yU = (y + 1) % size;

                    float dX = (heightMap[xR, y] - heightMap[xL, y]) * 4.5f;
                    float dY = (heightMap[x, yU] - heightMap[x, yD]) * 4.5f;
                    Vector3 n = new Vector3(-dX, -dY, 1f).normalized;

                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            SaveTexture(albedo, TexPath + "T_Lab_Wall_Albedo.png", false);
            SaveTexture(normal, TexPath + "T_Lab_Wall_Normal.png", true);
            SaveTexture(mask, TexPath + "T_Lab_Wall_Mask.png", false);
        }

        private static void GenerateServerTextures()
        {
            int size = 512;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D emission = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color col = new Color(0.07f, 0.08f, 0.09f);
                    Color emit = Color.black;

                    int bay = y / 128;
                    int bayY = y % 128;
                    bool isBorder = (x < 16 || x > size - 16 || bayY < 8 || bayY > 120);

                    if (isBorder)
                    {
                        col = new Color(0.04f, 0.04f, 0.05f);
                    }
                    else
                    {
                        // Drive caddies
                        if (x > 35 && x < 330 && bayY > 18 && bayY < 110)
                        {
                            if (bayY % 8 < 3) col = new Color(0.015f, 0.015f, 0.02f);
                            else col = new Color(0.12f, 0.13f, 0.15f);
                        }

                        // Diagnostic LED Matrix
                        if (x > 360 && x < 485 && bayY > 20 && bayY < 108)
                        {
                            int ledCol = (x - 360) / 28;
                            int ledRow = (bayY - 20) / 18;
                            int ledX = (x - 360) % 28;
                            int ledY = (bayY - 20) % 18;

                            if (ledX >= 4 && ledX <= 18 && ledY >= 4 && ledY <= 14)
                            {
                                int hash = (bay * 17 + ledCol * 11 + ledRow * 23);
                                if (hash % 6 == 0)
                                {
                                    emit = new Color(1.8f, 0.8f, 0.1f);
                                    col = new Color(1f, 0.7f, 0.1f);
                                }
                                else if (hash % 7 == 0)
                                {
                                    emit = new Color(2.0f, 0.15f, 0.15f);
                                    col = new Color(0.9f, 0.15f, 0.15f);
                                }
                                else if (hash % 3 == 0)
                                {
                                    emit = new Color(0.2f, 1.2f, 1.8f);
                                    col = new Color(0.1f, 0.8f, 1f);
                                }
                                else
                                {
                                    emit = new Color(0.1f, 1.4f, 0.3f);
                                    col = new Color(0.1f, 0.9f, 0.25f);
                                }
                            }
                        }
                    }

                    albedo.SetPixel(x, y, col);
                    emission.SetPixel(x, y, emit);
                }
            }

            SaveTexture(albedo, TexPath + "T_Lab_Server_Albedo.png", false);
            SaveTexture(emission, TexPath + "T_Lab_Server_Emission.png", false);
        }

        private static void GenerateConsoleTextures()
        {
            int size = 512;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D emission = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color col = new Color(0.09f, 0.10f, 0.11f);
                    Color emit = Color.black;

                    bool isScreen = (x > 30 && x < 482 && y > 150 && y < 495);
                    bool isDeck = (x > 40 && x < 472 && y > 25 && y < 135);

                    if (isScreen)
                    {
                        col = new Color(0.02f, 0.03f, 0.06f);

                        // Red Alert Header Banner
                        if (y > 440 && y < 485)
                        {
                            col = new Color(0.7f, 0.08f, 0.08f);
                            emit = new Color(1.8f, 0.2f, 0.2f);
                        }

                        // Oscilloscope waveform line
                        float sine = Mathf.Sin((x - 30) * 0.08f) * 35f + 300f;
                        if (Mathf.Abs(y - sine) < 4.0f)
                        {
                            col = new Color(0.2f, 0.95f, 1.0f);
                            emit = new Color(0.4f, 1.6f, 2.0f);
                        }

                        // Secondary diagnostic telemetry bars
                        if (y > 175 && y < 225 && (x / 24) % 2 == 0)
                        {
                            col = new Color(0.9f, 0.6f, 0.1f);
                            emit = new Color(1.4f, 0.8f, 0.1f);
                        }
                    }
                    else if (isDeck)
                    {
                        int kX = (x - 40) % 20;
                        int kY = (y - 25) % 20;
                        if (kX > 3 && kY > 3)
                        {
                            col = new Color(0.16f, 0.17f, 0.20f);
                            emit = new Color(0.08f, 0.25f, 0.5f);
                        }
                    }

                    albedo.SetPixel(x, y, col);
                    emission.SetPixel(x, y, emit);
                }
            }

            SaveTexture(albedo, TexPath + "T_Lab_Console_Albedo.png", false);
            SaveTexture(emission, TexPath + "T_Lab_Console_Emission.png", false);
        }

        private static void GenerateHazardStripeTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int diag = (x + y) / 20;
                    Color c = (diag % 2 == 0) ? new Color(0.94f, 0.74f, 0.08f) : new Color(0.07f, 0.07f, 0.08f);
                    tex.SetPixel(x, y, c);
                }
            }

            SaveTexture(tex, TexPath + "T_Lab_Hazard_Stripe.png", false);
        }

        private static void GenerateGlassTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float noise = Mathf.PerlinNoise(x * 0.1f, y * 0.1f) * 0.1f;
                    Color c = new Color(0.2f, 0.85f, 1.0f, 0.45f + noise);
                    tex.SetPixel(x, y, c);
                }
            }

            SaveTexture(tex, TexPath + "T_Lab_Glass.png", false);
        }

        private static void SaveTexture(Texture2D tex, string path, bool isNormal)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !isNormal && !path.Contains("Mask");
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 2. MATERIALS CONFIGURATION
        // ══════════════════════════════════════════════════════════════════════════
        private static void CreateMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            // Floor
            Material matFloor = GetOrCreateMaterial(MatPath + "M_Lab_Floor_Tiles.mat", litShader);
            matFloor.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Floor_Albedo.png"));
            matFloor.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Floor_Normal.png"));
            matFloor.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Floor_Mask.png"));
            SetKeyword(matFloor, "_METALLICSPECGLOSSMAP", true);
            SetKeyword(matFloor, "_NORMALMAP", true);
            matFloor.SetTextureScale("_BaseMap", new Vector2(10f, 10f));
            matFloor.SetTextureScale("_BumpMap", new Vector2(10f, 10f));
            matFloor.SetTextureScale("_MetallicGlossMap", new Vector2(10f, 10f));
            EditorUtility.SetDirty(matFloor);

            // Wall
            Material matWall = GetOrCreateMaterial(MatPath + "M_Lab_Wall_Panels.mat", litShader);
            matWall.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Wall_Albedo.png"));
            matWall.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Wall_Normal.png"));
            matWall.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Wall_Mask.png"));
            SetKeyword(matWall, "_METALLICSPECGLOSSMAP", true);
            SetKeyword(matWall, "_NORMALMAP", true);
            matWall.SetTextureScale("_BaseMap", new Vector2(6f, 1.5f));
            matWall.SetTextureScale("_BumpMap", new Vector2(6f, 1.5f));
            matWall.SetTextureScale("_MetallicGlossMap", new Vector2(6f, 1.5f));
            EditorUtility.SetDirty(matWall);

            // Server
            Material matServer = GetOrCreateMaterial(MatPath + "M_Lab_Server.mat", litShader);
            matServer.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Server_Albedo.png"));
            matServer.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Server_Emission.png"));
            matServer.SetColor("_EmissionColor", Color.white * 2.8f);
            matServer.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetKeyword(matServer, "_EMISSION", true);
            matServer.SetFloat("_Smoothness", 0.55f);
            matServer.SetFloat("_Metallic", 0.75f);
            EditorUtility.SetDirty(matServer);

            // Console
            Material matConsole = GetOrCreateMaterial(MatPath + "M_Lab_Console.mat", litShader);
            matConsole.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Console_Albedo.png"));
            matConsole.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Console_Emission.png"));
            matConsole.SetColor("_EmissionColor", Color.white * 3.0f);
            matConsole.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetKeyword(matConsole, "_EMISSION", true);
            matConsole.SetFloat("_Smoothness", 0.5f);
            matConsole.SetFloat("_Metallic", 0.65f);
            EditorUtility.SetDirty(matConsole);

            // Hazard Stripe
            Material matHazard = GetOrCreateMaterial(MatPath + "M_Lab_Hazard.mat", litShader);
            matHazard.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Lab_Hazard_Stripe.png"));
            matHazard.SetFloat("_Smoothness", 0.35f);
            matHazard.SetFloat("_Metallic", 0.25f);
            EditorUtility.SetDirty(matHazard);

            // Quantum Containment Fluid / Residue (Luminous Cyan)
            Material matQuantum = GetOrCreateMaterial(MatPath + "M_Lab_QuantumResidue.mat", litShader);
            matQuantum.SetColor("_BaseColor", new Color(0.12f, 0.88f, 1.0f, 0.9f));
            matQuantum.SetColor("_EmissionColor", new Color(0.15f, 1.6f, 2.5f) * 2.8f);
            matQuantum.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetKeyword(matQuantum, "_EMISSION", true);
            matQuantum.SetFloat("_Smoothness", 0.95f);
            matQuantum.SetFloat("_Metallic", 0.4f);
            EditorUtility.SetDirty(matQuantum);

            // Neon Tube (Cold White-Cyan Fluorescent Glow)
            Material matNeon = GetOrCreateMaterial(MatPath + "M_Lab_NeonTube.mat", litShader);
            matNeon.SetColor("_BaseColor", new Color(0.9f, 0.96f, 1.0f));
            matNeon.SetColor("_EmissionColor", new Color(0.85f, 0.95f, 1.0f) * 3.0f);
            matNeon.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetKeyword(matNeon, "_EMISSION", true);
            matNeon.SetFloat("_Smoothness", 0.8f);
            EditorUtility.SetDirty(matNeon);

            // Shattered Glass
            Material matGlass = GetOrCreateMaterial(MatPath + "M_Lab_ShatteredGlass.mat", litShader);
            matGlass.SetColor("_BaseColor", new Color(0.4f, 0.85f, 1.0f, 0.45f));
            matGlass.SetColor("_EmissionColor", new Color(0.1f, 0.6f, 0.9f) * 1.5f);
            matGlass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetKeyword(matGlass, "_EMISSION", true);
            matGlass.SetFloat("_Smoothness", 0.98f);
            matGlass.SetFloat("_Metallic", 0.1f);
            matGlass.SetFloat("_Surface", 1); // Transparent
            matGlass.SetFloat("_Blend", 0); // Alpha
            matGlass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            matGlass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            matGlass.SetInt("_ZWrite", 0);
            matGlass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(matGlass);

            AssetDatabase.SaveAssets();
        }

        private static void SetKeyword(Material mat, string keyword, bool enabled)
        {
            var kw = new LocalKeyword(mat.shader, keyword);
            if (kw.isValid)
            {
                mat.SetKeyword(kw, enabled);
            }
            else
            {
                if (enabled) mat.EnableKeyword(keyword);
                else mat.DisableKeyword(keyword);
            }
        }

        private static Material GetOrCreateMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 3. ASSEMBLE LAB SCENE
        // ══════════════════════════════════════════════════════════════════════════
        private static void AssembleLabScene()
        {
            GameObject mapRoot = GameObject.Find("Map_SilentCity");
            if (mapRoot == null) return;

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_Floor_Tiles.mat");
            Material matWall = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_Wall_Panels.mat");
            Material matServer = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_Server.mat");
            Material matConsole = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_Console.mat");
            Material matHazard = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_Hazard.mat");
            Material matQuantum = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_QuantumResidue.mat");
            Material matGlass = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_ShatteredGlass.mat");
            Material matNeon = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Lab_NeonTube.mat");

            // 1. Floor
            Transform plane = mapRoot.transform.Find("Plane");
            if (plane != null)
            {
                MeshRenderer mr = plane.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = matFloor;
            }

            // 2. High Perimeter Walls (5m North, East, West; 1.8m South to protect camera sightline)
            AssemblePerimeterWallsAndColumns(mapRoot, matWall, matHazard);

            // Clean legacy fixtures and particles if any
            Transform legacyFixtures = mapRoot.transform.Find("LabFixtures");
            if (legacyFixtures != null) Object.DestroyImmediate(legacyFixtures.gameObject);

            Transform legacyParticles = mapRoot.transform.Find("LabParticles");
            if (legacyParticles != null) Object.DestroyImmediate(legacyParticles.gameObject);

            // 3. Clean root container for all visual decorations under Map_SilentCity
            Transform existingDecor = mapRoot.transform.Find("Lab_Decorations");
            if (existingDecor != null) Object.DestroyImmediate(existingDecor.gameObject);

            // Also clean legacy visuals under individual blocks if any
            for (int i = 1; i <= 6; i++)
            {
                Transform b = mapRoot.transform.Find("B" + i);
                if (b != null)
                {
                    Transform v = b.Find("ServerVisuals") ?? b.Find("CryoVisuals") ?? b.Find("ConsoleVisuals");
                    if (v != null) Object.DestroyImmediate(v.gameObject);
                    MeshRenderer bMr = b.GetComponent<MeshRenderer>();
                    if (bMr != null) bMr.sharedMaterial = matWall;
                }
            }

            GameObject decorRoot = new GameObject("Lab_Decorations");
            decorRoot.transform.SetParent(mapRoot.transform, false);

            // 4. Dress Obstacle Blocks (Visible from central aisle and player approach)
            // B1: Server Cluster (Background Left)
            DecorateServerCluster(decorRoot.transform, new Vector3(-8f, 1.5f, 8f), new Vector3(4f, 3f, 3.5f), true, matServer, matWall, matHazard);
            // B4: Server Cluster (Foreground Right)
            DecorateServerCluster(decorRoot.transform, new Vector3(8f, 1.5f, -8f), new Vector3(4f, 3f, 3.5f), false, matServer, matWall, matHazard);

            // B5: Diagnostic Console Station (Midground Left)
            DecorateControlStation(decorRoot.transform, new Vector3(-8.5f, 1.5f, 0f), new Vector3(3.5f, 3f, 5f), true, matConsole, matWall, matHazard);
            // B3: Monitoring Console Station (Midground Right)
            DecorateControlStation(decorRoot.transform, new Vector3(8.5f, 1.5f, 0f), new Vector3(3.5f, 3f, 5f), false, matConsole, matWall, matHazard);

            // B6: Cryo Bay Alpha (Foreground Left)
            DecorateCryoBay(decorRoot.transform, new Vector3(-8f, 1.5f, -8f), new Vector3(4f, 3f, 3.5f), true, matWall, matQuantum, matHazard, matGlass);
            // B2: Cryo Bay Beta (Background Right)
            DecorateCryoBay(decorRoot.transform, new Vector3(8f, 1.5f, 8f), new Vector3(4f, 3f, 3.5f), false, matWall, matQuantum, matHazard, matGlass);

            // 5. Central Breached Quantum Dais (Pedestal at 0, 0.5, 0)
            DecoratePedestal(decorRoot.transform, mapRoot.transform.Find("Pedestal"), matFloor, matHazard, matQuantum, matGlass);

            // 6. Wall-Mounted Failing Fluorescent Lights & Spotlights
            SetupWallFluorescentLights(decorRoot.transform, matWall, matNeon);

            // 7. Atmospheric Particles
            SetupAtmosphericParticles(decorRoot.transform);

            EditorUtility.SetDirty(mapRoot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mapRoot.scene);
        }

        private static void AssemblePerimeterWallsAndColumns(GameObject mapRoot, Material wallMat, Material hazardMat)
        {
            // North Wall: 5m high
            Transform wNorte = mapRoot.transform.Find("ParedeNorte");
            if (wNorte != null)
            {
                wNorte.position = new Vector3(0f, 2.5f, 15f);
                wNorte.localScale = new Vector3(30f, 5f, 1f);
                wNorte.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
            }

            // South Wall: 1.8m high (Preserves top-down / 3rd-person camera line of sight!)
            Transform wSul = mapRoot.transform.Find("ParedeSul");
            if (wSul != null)
            {
                wSul.position = new Vector3(0f, 0.9f, -15f);
                wSul.localScale = new Vector3(30f, 1.8f, 1f);
                wSul.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
            }

            // West Wall: 5m high
            Transform wOeste = mapRoot.transform.Find("ParedeOeste");
            if (wOeste != null)
            {
                wOeste.position = new Vector3(-15f, 2.5f, 0f);
                wOeste.localScale = new Vector3(1f, 5f, 30f);
                wOeste.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
            }

            // East Wall: 5m high
            Transform wLeste = mapRoot.transform.Find("ParedeLeste");
            if (wLeste != null)
            {
                wLeste.position = new Vector3(15f, 2.5f, 0f);
                wLeste.localScale = new Vector3(1f, 5f, 30f);
                wLeste.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
            }

            // Clean previous columns and girders
            Transform existingCols = mapRoot.transform.Find("WallColumns");
            if (existingCols != null) Object.DestroyImmediate(existingCols.gameObject);

            Transform existingGirders = mapRoot.transform.Find("CeilingGirders");
            if (existingGirders != null) Object.DestroyImmediate(existingGirders.gameObject);

            GameObject colsGroup = new GameObject("WallColumns");
            colsGroup.transform.SetParent(mapRoot.transform, false);

            float[] offsets = { -11f, -5.5f, 0f, 5.5f, 11f };

            // North Columns (Z = 14.5m)
            foreach (float ox in offsets)
            {
                CreateColumn(colsGroup.transform, new Vector3(ox, 2.5f, 14.5f), new Vector3(1.2f, 5.1f, 0.6f), wallMat, hazardMat);
            }

            // East Columns (X = 14.5m)
            foreach (float oz in offsets)
            {
                CreateColumn(colsGroup.transform, new Vector3(14.5f, 2.5f, oz), new Vector3(0.6f, 5.1f, 1.2f), wallMat, hazardMat);
            }

            // West Columns (X = -14.5m)
            foreach (float oz in offsets)
            {
                CreateColumn(colsGroup.transform, new Vector3(-14.5f, 2.5f, oz), new Vector3(0.6f, 5.1f, 1.2f), wallMat, hazardMat);
            }

            // South Wall Security Barrier Cap (Yellow Hazard Rim along South Wall top)
            GameObject southCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            southCap.name = "SouthWallBarrierCap";
            southCap.transform.SetParent(colsGroup.transform, false);
            southCap.transform.position = new Vector3(0f, 1.82f, -15f);
            southCap.transform.localScale = new Vector3(30.1f, 0.08f, 1.05f);
            Object.DestroyImmediate(southCap.GetComponent<Collider>());
            southCap.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

            // Facility Warning Sign on North Wall
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "FacilityHeaderSign";
            sign.transform.SetParent(colsGroup.transform, false);
            sign.transform.position = new Vector3(0f, 4.2f, 14.48f);
            sign.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            sign.transform.localScale = new Vector3(6.5f, 1.0f, 1f);
            Object.DestroyImmediate(sign.GetComponent<Collider>());
            sign.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        private static void CreateColumn(Transform parent, Vector3 pos, Vector3 scale, Material wallMat, Material hazardMat)
        {
            GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cube);
            col.name = "Column";
            col.transform.SetParent(parent, false);
            col.transform.position = pos;
            col.transform.localScale = scale;
            Object.DestroyImmediate(col.GetComponent<Collider>());
            col.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            // Hazard stripe mid-band
            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "HazardBand";
            band.transform.SetParent(col.transform, false);
            band.transform.localPosition = new Vector3(0f, 0f, 0f);
            band.transform.localScale = new Vector3(1.04f, 0.15f, 1.04f);
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 4. OBSTACLES DRESSING
        // ══════════════════════════════════════════════════════════════════════════
        private static void DecorateServerCluster(Transform parent, Vector3 center, Vector3 size, bool isLeftSide, Material serverMat, Material wallMat, Material hazardMat)
        {
            GameObject group = new GameObject(isLeftSide ? "Decor_Server_Left" : "Decor_Server_Right");
            group.transform.SetParent(parent, false);

            float aisleX = isLeftSide ? (center.x + size.x * 0.5f + 0.02f) : (center.x - size.x * 0.5f - 0.02f);
            float aisleRotY = isLeftSide ? -90f : 90f;

            // Aisle-facing server racks (Dual Rack Bays facing center corridor)
            for (int r = -1; r <= 1; r += 2)
            {
                GameObject rack = GameObject.CreatePrimitive(PrimitiveType.Quad);
                rack.name = "AisleRack_" + r;
                rack.transform.SetParent(group.transform, false);
                rack.transform.position = new Vector3(aisleX, center.y, center.z + r * (size.z * 0.24f));
                rack.transform.rotation = Quaternion.Euler(0f, aisleRotY, 0f);
                rack.transform.localScale = new Vector3(size.z * 0.44f, size.y * 0.85f, 1f);
                Object.DestroyImmediate(rack.GetComponent<Collider>());
                rack.GetComponent<MeshRenderer>().sharedMaterial = serverMat;
            }

            // Approach-facing server rack (South face facing player)
            float southZ = center.z - size.z * 0.5f - 0.02f;
            GameObject frontRack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            frontRack.name = "SouthFaceRack";
            frontRack.transform.SetParent(group.transform, false);
            frontRack.transform.position = new Vector3(center.x, center.y, southZ);
            frontRack.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            frontRack.transform.localScale = new Vector3(size.x * 0.82f, size.y * 0.85f, 1f);
            Object.DestroyImmediate(frontRack.GetComponent<Collider>());
            frontRack.GetComponent<MeshRenderer>().sharedMaterial = serverMat;

            // Roof exhaust vent towers
            GameObject vent = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vent.name = "RoofExhaustTower";
            vent.transform.SetParent(group.transform, false);
            vent.transform.position = new Vector3(center.x, center.y + size.y * 0.5f + 0.15f, center.z);
            vent.transform.localScale = new Vector3(size.x * 0.65f, 0.3f, size.z * 0.65f);
            Object.DestroyImmediate(vent.GetComponent<Collider>());
            vent.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            // Hazard border trim on roof
            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "RoofHazardTrim";
            trim.transform.SetParent(group.transform, false);
            trim.transform.position = new Vector3(center.x, center.y + size.y * 0.5f + 0.02f, center.z);
            trim.transform.localScale = new Vector3(size.x * 0.98f, 0.05f, size.z * 0.98f);
            Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        private static void DecorateControlStation(Transform parent, Vector3 center, Vector3 size, bool isLeftSide, Material consoleMat, Material wallMat, Material hazardMat)
        {
            GameObject group = new GameObject(isLeftSide ? "Decor_Console_Left" : "Decor_Console_Right");
            group.transform.SetParent(parent, false);

            float aisleX = isLeftSide ? (center.x + size.x * 0.5f) : (center.x - size.x * 0.5f);
            float outDir = isLeftSide ? 1f : -1f;
            float yRot = isLeftSide ? -90f : 90f;

            // 2 Large Angled Diagnostic Workstations along the 5-meter corridor face!
            float[] zOffsets = { -1.35f, 1.35f };
            foreach (float zo in zOffsets)
            {
                Vector3 stationPos = new Vector3(aisleX, 0f, center.z + zo);

                // Lower keyboard desk counter
                GameObject desk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                desk.name = "DeskCounter";
                desk.transform.SetParent(group.transform, false);
                desk.transform.position = stationPos + new Vector3(outDir * 0.22f, 1.05f, 0f);
                desk.transform.localScale = new Vector3(0.44f, 0.08f, 1.9f);
                Object.DestroyImmediate(desk.GetComponent<Collider>());
                desk.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                // Slanted terminal screen angled 28 degrees up towards the camera
                GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screen.name = "ConsoleScreen";
                screen.transform.SetParent(group.transform, false);
                screen.transform.position = stationPos + new Vector3(outDir * 0.08f, 1.65f, 0f);
                screen.transform.rotation = Quaternion.Euler(28f, yRot, 0f);
                screen.transform.localScale = new Vector3(1.85f, 0.95f, 1f);
                Object.DestroyImmediate(screen.GetComponent<Collider>());
                screen.GetComponent<MeshRenderer>().sharedMaterial = consoleMat;

                // Overhead status indicator bar
                GameObject status = GameObject.CreatePrimitive(PrimitiveType.Cube);
                status.name = "StatusBar";
                status.transform.SetParent(group.transform, false);
                status.transform.position = stationPos + new Vector3(outDir * 0.06f, 2.45f, 0f);
                status.transform.localScale = new Vector3(0.12f, 0.14f, 1.9f);
                Object.DestroyImmediate(status.GetComponent<Collider>());
                status.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
            }

            // Approach monitor facing player spawn (South face)
            float southZ = center.z - size.z * 0.5f - 0.02f;
            GameObject frontMonitor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            frontMonitor.name = "SouthFaceMonitor";
            frontMonitor.transform.SetParent(group.transform, false);
            frontMonitor.transform.position = new Vector3(center.x, 1.55f, southZ);
            frontMonitor.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
            frontMonitor.transform.localScale = new Vector3(2.2f, 0.95f, 1f);
            Object.DestroyImmediate(frontMonitor.GetComponent<Collider>());
            frontMonitor.GetComponent<MeshRenderer>().sharedMaterial = consoleMat;

            // Roof conduits
            GameObject conduit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            conduit.name = "RoofConduit";
            conduit.transform.SetParent(group.transform, false);
            conduit.transform.position = new Vector3(center.x, center.y + size.y * 0.5f + 0.12f, center.z);
            conduit.transform.localScale = new Vector3(size.x * 0.8f, 0.18f, size.z * 0.88f);
            Object.DestroyImmediate(conduit.GetComponent<Collider>());
            conduit.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
        }

        private static void DecorateCryoBay(Transform parent, Vector3 center, Vector3 size, bool isAlphaBay, Material wallMat, Material quantumMat, Material hazardMat, Material glassMat)
        {
            GameObject group = new GameObject(isAlphaBay ? "Decor_Cryo_Alpha" : "Decor_Cryo_Beta");
            group.transform.SetParent(parent, false);

            float aisleX = isAlphaBay ? (center.x + size.x * 0.5f) : (center.x - size.x * 0.5f);
            float outDir = isAlphaBay ? 1f : -1f;

            // 2 Cylindrical Stasis Pods along the aisle edge
            float[] zOffsets = { -0.95f, 0.95f };
            for (int i = 0; i < zOffsets.Length; i++)
            {
                float zo = zOffsets[i];
                bool isBreached = isAlphaBay && (i == 0); // Breached chamber with spill

                Vector3 podPos = new Vector3(aisleX + outDir * 0.18f, 1.35f, center.z + zo);

                // Base platform ring
                GameObject baseRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseRing.name = "PodBase_" + i;
                baseRing.transform.SetParent(group.transform, false);
                baseRing.transform.position = new Vector3(podPos.x, 0.18f, podPos.z);
                baseRing.transform.localScale = new Vector3(0.85f, 0.18f, 0.85f);
                Object.DestroyImmediate(baseRing.GetComponent<Collider>());
                baseRing.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

                // Pod glass/containment cylinder
                GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                core.name = isBreached ? "BreachedChamber" : "ActiveChamber";
                core.transform.SetParent(group.transform, false);
                core.transform.position = podPos;
                core.transform.localScale = new Vector3(0.68f, 1.0f, 0.68f);
                Object.DestroyImmediate(core.GetComponent<Collider>());
                core.GetComponent<MeshRenderer>().sharedMaterial = isBreached ? glassMat : quantumMat;

                // Top containment collar
                GameObject topCollar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                topCollar.name = "PodTop_" + i;
                topCollar.transform.SetParent(group.transform, false);
                topCollar.transform.position = new Vector3(podPos.x, 2.45f, podPos.z);
                topCollar.transform.localScale = new Vector3(0.85f, 0.15f, 0.85f);
                Object.DestroyImmediate(topCollar.GetComponent<Collider>());
                topCollar.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                // If breached, add fractured stasis shards and quantum chemical spill on floor
                if (isBreached)
                {
                    // Spill puddle on the floor
                    GameObject puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    puddle.name = "QuantumSpillPuddle";
                    puddle.transform.SetParent(group.transform, false);
                    puddle.transform.position = new Vector3(podPos.x + outDir * 0.45f, 0.005f, podPos.z);
                    puddle.transform.localScale = new Vector3(1.6f, 0.004f, 1.6f);
                    Object.DestroyImmediate(puddle.GetComponent<Collider>());
                    puddle.GetComponent<MeshRenderer>().sharedMaterial = quantumMat;

                    // Broken glass shards around puddle
                    for (int s = 0; s < 3; s++)
                    {
                        GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        shard.name = "CryoShard_" + s;
                        shard.transform.SetParent(group.transform, false);
                        shard.transform.position = new Vector3(podPos.x + outDir * (0.3f + s * 0.25f), 0.12f, podPos.z + (s - 1) * 0.35f);
                        shard.transform.rotation = Quaternion.Euler(Random.Range(-25f, 25f), s * 55f, Random.Range(-20f, 20f));
                        shard.transform.localScale = new Vector3(0.25f, 0.18f, 0.04f);
                        Object.DestroyImmediate(shard.GetComponent<Collider>());
                        shard.GetComponent<MeshRenderer>().sharedMaterial = glassMat;
                    }
                }
            }

            // Hazard border trim on roof
            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "CryoHazardTrim";
            trim.transform.SetParent(group.transform, false);
            trim.transform.position = new Vector3(center.x, center.y + size.y * 0.5f + 0.02f, center.z);
            trim.transform.localScale = new Vector3(size.x * 0.98f, 0.05f, size.z * 0.98f);
            Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 5. CENTRAL BREACHED QUANTUM DAIS (PEDESTAL)
        // ══════════════════════════════════════════════════════════════════════════
        private static void DecoratePedestal(Transform decorRoot, Transform pedestal, Material floorMat, Material hazardMat, Material quantumMat, Material glassMat)
        {
            if (pedestal == null) return;

            MeshRenderer mr = pedestal.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = floorMat;

            // Clean previous child visuals under pedestal
            Transform prevVisuals = pedestal.Find("QuantumDaisVisuals");
            if (prevVisuals != null) Object.DestroyImmediate(prevVisuals.gameObject);

            GameObject daisGroup = new GameObject("QuantumDaisVisuals");
            daisGroup.transform.SetParent(decorRoot, false);

            Vector3 pedPos = pedestal.position; // (0, 0.5, 0)

            // 1. Large Ground Containment Zone on Floor (Diameter 6.2m)
            GameObject floorZone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floorZone.name = "FloorContainmentRing";
            floorZone.transform.SetParent(daisGroup.transform, false);
            floorZone.transform.position = new Vector3(0f, 0.005f, 0f);
            floorZone.transform.localScale = new Vector3(6.2f, 0.005f, 6.2f);
            Object.DestroyImmediate(floorZone.GetComponent<Collider>());
            floorZone.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

            // 2. Stepped Containment Apron
            GameObject apron = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            apron.name = "ContainmentApron";
            apron.transform.SetParent(daisGroup.transform, false);
            apron.transform.position = new Vector3(0f, 0.15f, 0f);
            apron.transform.localScale = new Vector3(3.6f, 0.15f, 3.6f);
            Object.DestroyImmediate(apron.GetComponent<Collider>());
            apron.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // 3. Glowing Quantum Core Emitter Ring (Directly around cat pedestal)
            GameObject coreRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coreRing.name = "QuantumRing";
            coreRing.transform.SetParent(daisGroup.transform, false);
            coreRing.transform.position = new Vector3(0f, pedPos.y + 0.505f, 0f);
            coreRing.transform.localScale = new Vector3(1.5f, 0.04f, 1.5f);
            Object.DestroyImmediate(coreRing.GetComponent<Collider>());
            coreRing.GetComponent<MeshRenderer>().sharedMaterial = quantumMat;

            // 4. Shattered Glass Fragments (Cat broke free from stasis cylinder!)
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 25f;
                Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * 0.65f;

                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "GlassShard_" + i;
                shard.transform.SetParent(daisGroup.transform, false);
                shard.transform.position = new Vector3(offset.x, pedPos.y + 0.65f + (i % 2) * 0.12f, offset.z);
                shard.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), angle, Random.Range(-20f, 20f));
                shard.transform.localScale = new Vector3(0.28f, 0.55f + (i % 2) * 0.2f, 0.04f);
                Object.DestroyImmediate(shard.GetComponent<Collider>());
                shard.GetComponent<MeshRenderer>().sharedMaterial = glassMat;
            }

            // 5. Heavy Power Cables radiating outward into the floor
            Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            for (int i = 0; i < dirs.Length; i++)
            {
                GameObject cable = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cable.name = "PowerCable_" + i;
                cable.transform.SetParent(daisGroup.transform, false);
                cable.transform.position = dirs[i] * 2.3f + new Vector3(0f, 0.06f, 0f);
                if (dirs[i].x != 0) cable.transform.localScale = new Vector3(1.8f, 0.10f, 0.22f);
                else cable.transform.localScale = new Vector3(0.22f, 0.10f, 1.8f);
                Object.DestroyImmediate(cable.GetComponent<Collider>());
                cable.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
            }
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 6. ATMOSPHERIC LIGHTING & FAILING FLUORESCENTS
        // ══════════════════════════════════════════════════════════════════════════
        private static void SetupWallFluorescentLights(Transform parent, Material wallMat, Material neonMat)
        {
            GameObject fixturesGroup = new GameObject("LabFixtures");
            fixturesGroup.transform.SetParent(parent, false);

            // Wall sconce positions along perimeter columns (Never obstructing camera!)
            // West wall (X = -14.3m), East wall (X = 14.3m), North wall (Z = 14.3m)
            Vector3[] sconcePositions = {
                new Vector3(-14.3f, 3.6f, -8f),
                new Vector3(-14.3f, 3.6f, 0f),
                new Vector3(-14.3f, 3.6f, 8f),
                new Vector3(14.3f, 3.6f, -8f),
                new Vector3(14.3f, 3.6f, 0f),
                new Vector3(14.3f, 3.6f, 8f),
                new Vector3(-6f, 3.8f, 14.3f),
                new Vector3(6f, 3.8f, 14.3f)
            };

            for (int i = 0; i < sconcePositions.Length; i++)
            {
                Vector3 pos = sconcePositions[i];
                GameObject fixture = new GameObject("FluorescentSconce_" + i);
                fixture.transform.SetParent(fixturesGroup.transform, false);
                fixture.transform.position = pos;

                // Wall bracket casing
                GameObject casing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                casing.name = "FixtureCasing";
                casing.transform.SetParent(fixture.transform, false);
                casing.transform.position = pos;
                bool isSideWall = Mathf.Abs(pos.x) > 10f;
                casing.transform.localScale = isSideWall ? new Vector3(0.35f, 0.18f, 1.8f) : new Vector3(1.8f, 0.18f, 0.35f);
                Object.DestroyImmediate(casing.GetComponent<Collider>());
                casing.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                // Glowing neon tube
                GameObject tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tube.name = "NeonTube";
                tube.transform.SetParent(fixture.transform, false);
                tube.transform.position = pos + new Vector3(0f, -0.06f, 0f);
                if (isSideWall)
                {
                    tube.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    tube.transform.localScale = new Vector3(0.12f, 0.8f, 0.12f);
                }
                else
                {
                    tube.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    tube.transform.localScale = new Vector3(0.12f, 0.8f, 0.12f);
                }
                Object.DestroyImmediate(tube.GetComponent<Collider>());
                tube.GetComponent<MeshRenderer>().sharedMaterial = neonMat;

                // Failing fluorescent point light
                GameObject lightObj = new GameObject("TubeLight");
                lightObj.transform.SetParent(fixture.transform, false);
                lightObj.transform.position = pos + new Vector3(isSideWall ? (pos.x > 0 ? -0.4f : 0.4f) : 0f, -0.25f, isSideWall ? 0f : -0.4f);

                Light lt = lightObj.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(0.85f, 0.94f, 1.0f); // Cold neon blue-white
                lt.intensity = 1.8f;
                lt.range = 9.5f;
                lt.shadows = LightShadows.None;

                FlickeringLabLight flicker = lightObj.AddComponent<FlickeringLabLight>();
                var so = new SerializedObject(flicker);
                so.FindProperty("baseIntensity").floatValue = 1.8f;
                so.FindProperty("minIntensity").floatValue = 0.3f;
                so.FindProperty("maxIntensity").floatValue = 2.1f;
                so.FindProperty("noiseSpeed").floatValue = 12f + i * 2.2f;
                so.FindProperty("blackoutChance").floatValue = 0.08f;
                so.FindProperty("linkedEmissiveRenderer").objectReferenceValue = tube.GetComponent<MeshRenderer>();
                so.ApplyModifiedProperties();
            }

            // Directional Light: Deep atmospheric steel tone
            GameObject dirLightObj = GameObject.Find("Directional Light");
            if (dirLightObj != null)
            {
                Light dir = dirLightObj.GetComponent<Light>();
                if (dir != null)
                {
                    dir.color = new Color(0.38f, 0.48f, 0.64f);
                    dir.intensity = 0.30f;
                    dir.transform.rotation = Quaternion.Euler(50f, 35f, 0f);
                    dir.shadows = LightShadows.Soft;
                }
            }

            // Pedestal Lights
            GameObject spotObj = GameObject.Find("[Lighting_Lab]/Light_PedestalSpot");
            if (spotObj != null)
            {
                Light spot = spotObj.GetComponent<Light>();
                if (spot != null)
                {
                    spot.color = new Color(0.15f, 0.90f, 1.0f);
                    spot.intensity = 6.5f;
                    spot.range = 14f;
                    spot.spotAngle = 45f;
                }
            }

            GameObject glowObj = GameObject.Find("[Lighting_Lab]/Light_PedestalGlow");
            if (glowObj != null)
            {
                Light glow = glowObj.GetComponent<Light>();
                if (glow != null)
                {
                    glow.color = new Color(0.12f, 0.92f, 1.0f);
                    glow.intensity = 3.2f;
                    glow.range = 6.5f;
                }
            }
        }

        private static void SetupAtmosphericParticles(Transform parent)
        {
            GameObject fxGroup = new GameObject("LabParticles");
            fxGroup.transform.SetParent(parent, false);
            fxGroup.transform.position = new Vector3(0f, 1.5f, 0f);

            // Ambient Floating Dust Motes
            GameObject dustObj = new GameObject("PS_Lab_Dust");
            dustObj.transform.SetParent(fxGroup.transform, false);
            dustObj.transform.position = new Vector3(0f, 2.0f, 0f);

            ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 0.12f;
            main.startSize = 0.045f;
            main.maxParticles = 75;
            main.startColor = new Color(0.75f, 0.88f, 1.0f, 0.25f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 4f, 28f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.03f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

            // Broken Conduit Spark Emitter near damaged server cluster B1
            GameObject sparksObj = new GameObject("PS_Sparks_BrokenConduit");
            sparksObj.transform.SetParent(fxGroup.transform, false);
            sparksObj.transform.position = new Vector3(-8.5f, 2.6f, 7.8f);

            ParticleSystem psSparks = sparksObj.AddComponent<ParticleSystem>();
            var sMain = psSparks.main;
            sMain.loop = true;
            sMain.startLifetime = 0.4f;
            sMain.startSpeed = 3.5f;
            sMain.startSize = 0.06f;
            sMain.startColor = new Color(1.0f, 0.82f, 0.35f, 1.0f);
            sMain.gravityModifier = 1.3f;

            var sEmission = psSparks.emission;
            sEmission.rateOverTime = 0f;
            sEmission.SetBursts(new ParticleSystem.Burst[] {
                new ParticleSystem.Burst(0.6f, 6, 14, 1, 2.8f)
            });

            var sShape = psSparks.shape;
            sShape.shapeType = ParticleSystemShapeType.Cone;
            sShape.angle = 45f;
            sShape.radius = 0.12f;
        }

        private static void ConfigurePostProcessing()
        {
            GameObject gv = GameObject.Find("Global Volume");
            if (gv == null) return;

            Volume vol = gv.GetComponent<Volume>();
            if (vol == null || vol.sharedProfile == null) return;

            VolumeProfile prof = vol.sharedProfile;

            // Bloom
            if (prof.TryGet<Bloom>(out var bloom))
            {
                bloom.intensity.value = 1.45f;
                bloom.threshold.value = 0.80f;
                bloom.scatter.value = 0.70f;
            }

            // Tonemapping
            if (prof.TryGet<Tonemapping>(out var tm))
            {
                tm.mode.value = TonemappingMode.ACES;
            }

            // Vignette
            if (prof.TryGet<Vignette>(out var vig))
            {
                vig.intensity.value = 0.38f;
                vig.smoothness.value = 0.45f;
            }

            // Color Adjustments / Grading
            if (!prof.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj = prof.Add<ColorAdjustments>(true);
            }
            colorAdj.postExposure.value = 0.20f;
            colorAdj.contrast.value = 24f;
            colorAdj.colorFilter.value = new Color(0.92f, 0.98f, 1.06f);
            colorAdj.saturation.value = 8f;

            // Film Grain (for post-collapse sensor distortion)
            if (!prof.TryGet<FilmGrain>(out var grain))
            {
                grain = prof.Add<FilmGrain>(true);
            }
            grain.type.value = FilmGrainLookup.Medium1;
            grain.intensity.value = 0.18f;
            grain.response.value = 0.75f;

            // Chromatic Aberration
            if (!prof.TryGet<ChromaticAberration>(out var chroma))
            {
                chroma = prof.Add<ChromaticAberration>(true);
            }
            chroma.intensity.value = 0.14f;

            EditorUtility.SetDirty(prof);
        }
    }
}

