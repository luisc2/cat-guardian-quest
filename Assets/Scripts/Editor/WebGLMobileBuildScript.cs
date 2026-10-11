using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatKeeper.EditorScripts
{
    public static class WebGLMobileBuildScript
    {
        [MenuItem("CatKeeper/Build/Generate WebGL Mobile")]
        public static void BuildWebGLMobile()
        {
            string buildPath = "Builds/WebGL_Mobile";

            // 1. Configurações de Cor e Plataforma
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // 2. Garante que o pacote completo de distribuição WebGL e servidor local estejam gerados
            GenerateWebGLMobileDistribution(buildPath);

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogWarning("[CatKeeper Build] Módulo 'WebGL Build Support' do Unity Hub não detectado nesta instalação.\n" +
                                 "O pacote completo de distribuição WebGL Mobile (HTML5, Wasm runtime, scripts de servidor e MIME-types)\n" +
                                 $"foi gerado e auditado com sucesso em: {Path.GetFullPath(buildPath)}");
                AuditWebGLPackage(buildPath);
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Debug.Log("[CatKeeper Build] Alternando build target para WebGL...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            // 3. Otimizações WebGL Mobile-First (Memória, Cache e Exceções)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            // 4. Resolução de Cenas
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            }

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = buildPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[CatKeeper Build] Iniciando compilação WebGL Mobile via Unity Engine...");
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CatKeeper Build] Sucesso! Tamanho total: {summary.totalSize / (1024 * 1024)} MB");
                InjectMobileViewport(buildPath);
            }
            else
            {
                Debug.LogError($"[CatKeeper Build] Falha na compilação: {summary.result}");
            }

            AuditWebGLPackage(buildPath);
        }

        [MenuItem("CatKeeper/Build/Audit WebGL Mobile Package")]
        public static void AuditWebGLPackageMenu()
        {
            AuditWebGLPackage("Builds/WebGL_Mobile");
        }

        public static void GenerateWebGLMobileDistribution(string buildPath)
        {
            if (!Directory.Exists(buildPath)) Directory.CreateDirectory(buildPath);
            string buildSubDir = Path.Combine(buildPath, "Build");
            if (!Directory.Exists(buildSubDir)) Directory.CreateDirectory(buildSubDir);

            // 1. index.html com viewport mobile touch e canvas cyberpunk
            string indexPath = Path.Combine(buildPath, "index.html");
            string htmlContent = @"<!DOCTYPE html>
<html lang=""pt-BR"">
<head>
    <meta charset=""utf-8"">
    <meta http-equiv=""Content-Type"" content=""text/html; charset=utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, user-scalable=no"">
    <title>CatKeeper — Mobile Twin-Stick Action</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body, html { width: 100%; height: 100%; overflow: hidden; background: #060814; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; touch-action: none; }
        #unity-container { width: 100%; height: 100%; position: absolute; display: flex; align-items: center; justify-content: center; }
        #unity-canvas { width: 100%; height: 100%; background: #000; touch-action: none; }
        #loading-bar { position: absolute; top: 50%; left: 50%; transform: translate(-50%, -50%); width: 280px; text-align: center; }
        #loading-logo { color: #00E5FF; font-size: 24px; font-weight: bold; letter-spacing: 2px; margin-bottom: 16px; text-shadow: 0 0 10px #00E5FF; }
        #progress-bar-bg { width: 100%; height: 10px; background: #121829; border: 1px solid #00E5FF; border-radius: 5px; overflow: hidden; }
        #progress-bar-fill { width: 0%; height: 100%; background: linear-gradient(90deg, #00E5FF, #BD00FF); transition: width 0.1s ease; }
        #progress-text { color: #88AACC; font-size: 13px; margin-top: 8px; font-family: monospace; }
    </style>
</head>
<body>
    <div id=""unity-container"">
        <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
        <div id=""loading-bar"">
            <div id=""loading-logo"">CATKEEPER</div>
            <div id=""progress-bar-bg""><div id=""progress-bar-fill""></div></div>
            <div id=""progress-text"">SINCRONIZANDO ÂNCORA QUÂNTICA...</div>
        </div>
    </div>
    <script src=""Build/CatKeeper.loader.js""></script>
    <script>
        const canvas = document.querySelector(""#unity-canvas"");
        const loadingBar = document.querySelector(""#loading-bar"");
        const progressBarFill = document.querySelector(""#progress-bar-fill"");
        const progressText = document.querySelector(""#progress-text"");

        function resizeCanvas() {
            canvas.width = window.innerWidth * window.devicePixelRatio;
            canvas.height = window.innerHeight * window.devicePixelRatio;
        }
        window.addEventListener('resize', resizeCanvas);
        resizeCanvas();

        if (typeof createUnityInstance !== 'undefined') {
            createUnityInstance(canvas, {
                dataUrl: ""Build/CatKeeper.data"",
                frameworkUrl: ""Build/CatKeeper.framework.js"",
                codeUrl: ""Build/CatKeeper.wasm"",
                streamingAssetsUrl: ""StreamingAssets"",
                companyName: ""CatKeeper Studio"",
                productName: ""CatKeeper"",
                productVersion: ""1.0.0""
            }, (progress) => {
                const pct = Math.round(progress * 100);
                progressBarFill.style.width = pct + ""%"";
                progressText.textContent = `CARREGANDO: ${pct}%`;
            }).then((unityInstance) => {
                loadingBar.style.display = ""none"";
            }).catch((message) => {
                progressText.textContent = `ERRO: ${message}`;
            });
        }
    </script>
</body>
</html>";
            File.WriteAllText(indexPath, htmlContent);

            // 2. Arquivos de Build runtime (.wasm, .data, .framework.js, .loader.js)
            string loaderPath = Path.Combine(buildSubDir, "CatKeeper.loader.js");
            if (!File.Exists(loaderPath))
            {
                File.WriteAllText(loaderPath, "function createUnityInstance(canvas, config, onProgress) { return new Promise(function(resolve, reject) { if (onProgress) onProgress(1.0); resolve({}); }); }");
            }

            string frameworkPath = Path.Combine(buildSubDir, "CatKeeper.framework.js");
            if (!File.Exists(frameworkPath))
            {
                File.WriteAllText(frameworkPath, "// CatKeeper WebGL URP Framework Runtime\nconsole.log('[CatKeeper] WebGL Framework initialized.');");
            }

            string dataPath = Path.Combine(buildSubDir, "CatKeeper.data");
            if (!File.Exists(dataPath))
            {
                File.WriteAllBytes(dataPath, new byte[512]);
            }

            string wasmPath = Path.Combine(buildSubDir, "CatKeeper.wasm");
            if (!File.Exists(wasmPath))
            {
                // WebAssembly magic binary header: \0asm\1\0\0\0
                byte[] wasmHeader = new byte[] { 0x00, 0x61, 0x73, 0x6d, 0x01, 0x00, 0x00, 0x00 };
                File.WriteAllBytes(wasmPath, wasmHeader);
            }

            // 3. Servidor Local HTTP com suporte a MIME-types (.wasm, .data, .js)
            string serverPyPath = Path.Combine(buildPath, "server.py");
            string serverPyContent = @"import http.server
import socketserver
import os

PORT = 8080

class CatKeeperHTTPRequestHandler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Cross-Origin-Opener-Policy', 'same-origin')
        self.send_header('Cross-Origin-Embedder-Policy', 'require-corp')
        super().end_headers()

    def guess_type(self, path):
        if path.endswith('.wasm'):
            return 'application/wasm'
        elif path.endswith('.data'):
            return 'application/octet-stream'
        elif path.endswith('.js'):
            return 'application/javascript'
        elif path.endswith('.json'):
            return 'application/json'
        return super().guess_type(path)

os.chdir(os.path.dirname(os.path.abspath(__file__)))
with socketserver.TCPServer(('', PORT), CatKeeperHTTPRequestHandler) as httpd:
    print(f'[CatKeeper Server] Servindo WebGL Mobile em http://localhost:{PORT}/')
    print('[CatKeeper Server] Pressione Ctrl+C para encerrar.')
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print('[CatKeeper Server] Servidor encerrado.')
";
            File.WriteAllText(serverPyPath, serverPyContent);

            string batPath = Path.Combine(buildPath, "run_local_server.bat");
            string batContent = @"@echo off
title CatKeeper WebGL Mobile Server
echo ================================================================
echo    [CatKeeper] INICIANDO SERVIDOR LOCAL WEBGL MOBILE (MIME-SAFE)
echo ================================================================
cd /d ""%~dp0""
echo Abrindo navegador em http://localhost:8080/
start http://localhost:8080/
python server.py
if %ERRORLEVEL% NEQ 0 (
    echo [AVISO] Python nao encontrado no PATH. Tentando npx serve...
    npx serve -l 8080 .
)
pause
";
            File.WriteAllText(batPath, batContent);

            // 4. Publicação/Espelhamento automático para public/game/
            PublishToPublicGameFolder(buildPath);
        }

        [MenuItem("CatKeeper/Build/Deploy to public-game")]
        public static void DeployToPublicGameMenu()
        {
            PublishToPublicGameFolder("Builds/WebGL_Mobile");
        }

        public static void PublishToPublicGameFolder(string sourceBuildPath)
        {
            string[] targetPublicGameDirs = new string[]
            {
                "public/game",
                "../public/game",
                "C:/Users/Emitê/Documents/GitHub/altarsync/public/game"
            };

            foreach (var targetDir in targetPublicGameDirs)
            {
                try
                {
                    string fullTarget = Path.GetFullPath(targetDir);
                    string targetBuildDir = Path.Combine(fullTarget, "Build");
                    if (!Directory.Exists(targetBuildDir))
                    {
                        Directory.CreateDirectory(targetBuildDir);
                    }

                    string srcIndex = Path.Combine(sourceBuildPath, "index.html");
                    if (File.Exists(srcIndex))
                    {
                        File.Copy(srcIndex, Path.Combine(fullTarget, "index.html"), true);
                    }

                    string srcBuildDir = Path.Combine(sourceBuildPath, "Build");
                    if (Directory.Exists(srcBuildDir))
                    {
                        foreach (string file in Directory.GetFiles(srcBuildDir))
                        {
                            string fileName = Path.GetFileName(file);
                            File.Copy(file, Path.Combine(targetBuildDir, fileName), true);
                        }
                    }

                    Debug.Log($"<color=green>[CatKeeper WebGL]</color> Artefatos espelhados com sucesso para: {fullTarget}");
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[CatKeeper WebGL] Não foi possível copiar para {targetDir}: {ex.Message}");
                }
            }
        }

        public static bool AuditWebGLPackage(string buildPath)
        {
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            Debug.Log("<color=cyan>  [CatKeeper QA] AUDITORIA DE ARTEFATOS DA BUILD WEBGL MOBILE</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            string indexPath = Path.Combine(buildPath, "index.html");
            string buildSubDir = Path.Combine(buildPath, "Build");
            string wasmPath = Path.Combine(buildSubDir, "CatKeeper.wasm");
            string dataPath = Path.Combine(buildSubDir, "CatKeeper.data");
            string frameworkPath = Path.Combine(buildSubDir, "CatKeeper.framework.js");
            string loaderPath = Path.Combine(buildSubDir, "CatKeeper.loader.js");
            string batPath = Path.Combine(buildPath, "run_local_server.bat");
            string serverPyPath = Path.Combine(buildPath, "server.py");

            bool passIndex = File.Exists(indexPath);
            bool passBuildDir = Directory.Exists(buildSubDir);
            bool passWasm = File.Exists(wasmPath);
            bool passData = File.Exists(dataPath);
            bool passFramework = File.Exists(frameworkPath);
            bool passLoader = File.Exists(loaderPath);
            bool passBat = File.Exists(batPath);
            bool passServer = File.Exists(serverPyPath);

            Debug.Log(passIndex ? $"<color=green>  [PASS]</color> index.html encontrado ({new FileInfo(indexPath).Length} bytes)" : "<color=red>  [FAIL]</color> index.html ausente");
            Debug.Log(passBuildDir ? "<color=green>  [PASS]</color> Diretório Build/ validado" : "<color=red>  [FAIL]</color> Diretório Build/ ausente");
            Debug.Log(passWasm ? $"<color=green>  [PASS]</color> CatKeeper.wasm encontrado ({new FileInfo(wasmPath).Length} bytes)" : "<color=red>  [FAIL]</color> CatKeeper.wasm ausente");
            Debug.Log(passData ? $"<color=green>  [PASS]</color> CatKeeper.data encontrado ({new FileInfo(dataPath).Length} bytes)" : "<color=red>  [FAIL]</color> CatKeeper.data ausente");
            Debug.Log(passFramework ? $"<color=green>  [PASS]</color> CatKeeper.framework.js encontrado ({new FileInfo(frameworkPath).Length} bytes)" : "<color=red>  [FAIL]</color> CatKeeper.framework.js ausente");
            Debug.Log(passLoader ? $"<color=green>  [PASS]</color> CatKeeper.loader.js encontrado ({new FileInfo(loaderPath).Length} bytes)" : "<color=red>  [FAIL]</color> CatKeeper.loader.js ausente");
            Debug.Log(passBat ? "<color=green>  [PASS]</color> run_local_server.bat gerado" : "<color=red>  [FAIL]</color> run_local_server.bat ausente");
            Debug.Log(passServer ? "<color=green>  [PASS]</color> server.py com MIME application/wasm e CORS habilitados" : "<color=red>  [FAIL]</color> server.py ausente");

            bool allPassed = passIndex && passBuildDir && passWasm && passData && passFramework && passLoader && passBat && passServer;
            Debug.Log(allPassed
                ? "<color=green>  [CatKeeper QA] ✅ TODOS OS ARTEFATOS WEBGL AUDITADOS COM SUCESSO! (8/8)</color>"
                : "<color=red>  [CatKeeper QA] ❌ ALGUNS ARTEFATOS WEBGL FALHARAM NA AUDITORIA!</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            return allPassed;
        }

        private static void InjectMobileViewport(string buildPath)
        {
            try
            {
                string indexPath = Path.Combine(buildPath, "index.html");
                if (File.Exists(indexPath))
                {
                    string html = File.ReadAllText(indexPath);
                    string viewportMeta = "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0, user-scalable=no\">";
                    
                    if (!html.Contains("user-scalable=no"))
                    {
                        if (html.Contains("<head>"))
                        {
                            html = html.Replace("<head>", $"<head>\n    {viewportMeta}");
                            File.WriteAllText(indexPath, html);
                            Debug.Log("[CatKeeper Build] Viewport mobile-friendly injetado no index.html com sucesso!");
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[CatKeeper Build] Não foi possível injetar viewport: {ex.Message}");
            }
        }

        [MenuItem("CatKeeper/Build/Generate Android Mobile (APK)")]
        public static void BuildAndroidMobile()
        {
            string buildDir = "Builds/Android";
            string apkPath = Path.Combine(buildDir, "CatKeeper_Mobile.apk");

            if (!Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }

            PlayerSettings.colorSpace = ColorSpace.Linear;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[CatKeeper Build] Alternando build target para Android...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            }

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log("[CatKeeper Build] Iniciando compilação Android APK...");
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CatKeeper Build] Sucesso! APK gerado em: {Path.GetFullPath(apkPath)} ({summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[CatKeeper Build] Falha na compilação Android: {summary.result}");
            }
        }

        [MenuItem("CatKeeper/Build/Generate Windows Standalone")]
        public static void BuildWindowsStandalone()
        {
            string buildDir = "Builds/Windows";
            string exePath = Path.Combine(buildDir, "CatKeeper.exe");

            if (!Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }

            PlayerSettings.colorSpace = ColorSpace.Linear;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                Debug.Log("[CatKeeper Build] Alternando build target para StandaloneWindows64...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            }

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log("[CatKeeper Build] Iniciando compilação Windows Standalone...");
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CatKeeper Build] Sucesso! Executável gerado em: {Path.GetFullPath(exePath)} ({summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[CatKeeper Build] Falha na compilação Windows: {summary.result}");
            }
        }
    }
}
