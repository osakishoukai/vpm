using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Networking;
using VRC.SDKBase.Editor.BuildPipeline;

namespace com.osakishokai.osakigameengine.editor
{
    // 体を隠す・代役を撮る席の Animator は VRCAnimatorTrackingControl を使う。型は avatars SDK の VRCSDK3A.dll にだけ在り、
    // World の SDK には無い(在るのは抽象の親だけ)。配り直しはできないので、買った人の PC が VRChat の公式の配布元から取る。
    // avatars を依存に書かないのは、World の案件に avatars の物を足すのを VCC が止めるため(VPMの配り方.md)。
    public static class TrackingControlDll
    {
        public const string TypeName = "VRC.SDK3.Avatars.Components.VRCAnimatorTrackingControl, VRCSDK3A";
        private const string DllGuid = "67cc4cb7839cd3741b63733d5adf0442";
        // DLL を入れた後の最初のドメインの読み直しで Reattach を流す印
        internal const string InstalledKey = "OGE.TrackingControlDll.Installed";
        private const string DestFolder = "Assets/AvatarRecSDK/VRCSDK3A";
        private const string DllRel = "Runtime/VRCSDK/Plugins/VRCSDK3A.dll";
        private const string DllMetaRel = DllRel + ".meta";
        private const string EditorRel = "Editor/VRCSDK/SDK3A/Components3/VRCAnimatorTrackingControlEditor.cs";
        private const string AvatarsPackage = "com.vrchat.avatars";
        // VCC が読むのと同じ公式の一覧。zip の場所と SHA256 はここから取る
        private const string OfficialIndex = "https://packages.vrchat.com/official?download";

        public static bool IsAvailable()
        {
            return Type.GetType(TypeName) != null;
        }

        [MenuItem("Tools/OsakiGameEngine/Ensure Tracking Control DLL")]
        public static void EnsureMenu()
        {
            if (IsAvailable())
            {
                Debug.Log("[OGE] tracking control DLL: OK (VRCSDK3A is loaded)");
                return;
            }
            string msg;
            bool ok = TryInstall(out msg);
            if (ok) Debug.Log("[OGE] tracking control DLL: " + msg);
            else Debug.LogError("[OGE] tracking control DLL: " + msg);
        }

        public static string WorldsSdkVersion()
        {
            return ReadPackageVersion(Path.Combine(ProjectRoot(), "Packages", "com.vrchat.worlds", "package.json"));
        }

        public static bool TryInstall(out string message)
        {
            string version = WorldsSdkVersion();
            if (version == null) { message = "worlds SDK version not found"; return false; }

            var log = new List<string>();
            string repoDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VRChatCreatorCompanion", "Repos", AvatarsPackage);
            foreach (string name in new[] { "vrc-get-" + AvatarsPackage + "-" + version + ".zip", AvatarsPackage + "-" + version + ".zip" })
            {
                string zip = Path.Combine(repoDir, name);
                if (!File.Exists(zip)) continue;
                try
                {
                    ExtractFromZip(zip);
                    AssetDatabase.Refresh();
                    message = "installed " + version + " from VCC cache: " + zip + " -> " + DestFolder;
                    return true;
                }
                catch (Exception e) { log.Add("VCC zip failed (" + zip + "): " + e.Message); }
            }
            string temp = Path.Combine(ProjectRoot(), "Temp", "oge-" + AvatarsPackage + "-" + version + ".zip");
            try
            {
                string url = Download(version, temp);
                ExtractFromZip(temp);
                AssetDatabase.Refresh();
                message = "installed " + version + " from " + url + " -> " + DestFolder;
                return true;
            }
            catch (Exception e) { log.Add("download failed: " + e.Message); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            message = "could not get VRCSDK3A.dll for SDK " + version + ": " + string.Join(" | ", log);
            return false;
        }

        // DLL が無い間に読まれた Animator は、型が分からない部品をメモリの上で落とし、DLL が入っても戻らない(Unity を開き直すまで、体が隠れないワールドが焼ける)。
        // 物(ファイル)より部品が少ない Animator をメモリから捨てて読み直す。戻り値は、それでも足りない物
        public static List<string> Reattach()
        {
            var bad = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                int want = Wanted(path);
                if (want == 0 || Attached(path) >= want) continue;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o) Resources.UnloadAsset(o);
                if (Attached(path) < want) bad.Add(path);
            }
            return bad;
        }

        // ファイルの中で、ステートが指している「DLL の部品」の数
        private static int Wanted(string path)
        {
            string text = path.EndsWith(".controller") ? File.ReadAllText(Path.GetFullPath(path)) : "";
            if (!text.Contains(DllGuid)) return 0;
            var ids = new HashSet<string>();
            foreach (string block in text.Split(new[] { "--- !u!" }, StringSplitOptions.None))
                if (block.StartsWith("114 &") && block.Contains(DllGuid)) ids.Add(Regex.Match(block, @"&(-?\d+)").Groups[1].Value);
            int n = 0;
            foreach (Match m in Regex.Matches(text, @"^\s*- \{fileID: (-?\d+)\}", RegexOptions.Multiline)) if (ids.Contains(m.Groups[1].Value)) n++;
            return n;
        }

        private static int Attached(string path)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!ctrl) return 0;
            int n = 0;
            foreach (var b in ctrl.GetBehaviours<StateMachineBehaviour>()) if (b && b.GetType().Assembly.GetName().Name == "VRCSDK3A") n++;
            return n;
        }

        // 公式の一覧から同じ版の zip を引き、SHA256 が合った時だけ file に残す
        private static string Download(string version, string file)
        {
            JToken entry = JObject.Parse(System.Text.Encoding.UTF8.GetString(Get(OfficialIndex)))
                ["packages"]?[AvatarsPackage]?["versions"]?[version];
            string url = (string)entry?["url"], sha = (string)entry?["zipSHA256"];
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(sha)) throw new Exception(AvatarsPackage + " " + version + " is not in " + OfficialIndex);
            byte[] zip = Get(url);
            string got;
            using (var h = SHA256.Create()) got = BitConverter.ToString(h.ComputeHash(zip)).Replace("-", "");
            if (!string.Equals(got, sha, StringComparison.OrdinalIgnoreCase)) throw new Exception("SHA256 mismatch: " + url);
            File.WriteAllBytes(file, zip);
            return url;
        }

        private static byte[] Get(string url)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 60;
                var op = req.SendWebRequest();
                try
                {
                    while (!op.isDone)
                    {
                        EditorUtility.DisplayProgressBar("Osaki Game Engine", "VRChat の公式の配布元から VRCSDK3A.dll を取っています", op.progress);
                        System.Threading.Thread.Sleep(20);
                    }
                }
                finally { EditorUtility.ClearProgressBar(); }
                if (req.result != UnityWebRequest.Result.Success) throw new Exception(req.error + ": " + url);
                return req.downloadHandler.data;
            }
        }

        private static void ExtractFromZip(string zipPath)
        {
            using (var zf = ZipFile.OpenRead(zipPath))
            {
                byte[] dll = ReadEntry(zf, DllRel);
                byte[] meta = zf.GetEntry(DllMetaRel) != null ? ReadEntry(zf, DllMetaRel) : null;
                byte[] ed = ReadEntry(zf, EditorRel);
                CopyInto(dll, meta, ed);
            }
        }

        private static byte[] ReadEntry(ZipArchive zf, string path)
        {
            var e = zf.GetEntry(path);
            if (e == null) throw new FileNotFoundException(path + " not in zip");
            using (var s = e.Open())
            using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
        }

        private static void CopyInto(byte[] dll, byte[] dllMeta, byte[] editorCs)
        {
            string dest = Path.Combine(ProjectRoot(), DestFolder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.Combine(dest, "Editor"));
            if (dllMeta != null) File.WriteAllBytes(Path.Combine(dest, "VRCSDK3A.dll.meta"), dllMeta);
            File.WriteAllBytes(Path.Combine(dest, "VRCSDK3A.dll"), dll);
            File.WriteAllBytes(Path.Combine(dest, "Editor", "VRCAnimatorTrackingControlEditor.cs"), editorCs);
            SessionState.SetBool(InstalledKey, true);
        }

        private static string ProjectRoot() { return Directory.GetParent(Application.dataPath).FullName; }

        private static string ReadPackageVersion(string packageJson)
        {
            if (!File.Exists(packageJson)) return null;
            foreach (string line in File.ReadAllLines(packageJson))
            {
                string t = line.Trim();
                if (!t.StartsWith("\"version\"")) continue;
                int colon = t.IndexOf(':');
                if (colon < 0) continue;
                return t.Substring(colon + 1).Trim().Trim(',').Trim('"');
            }
            return null;
        }
    }

    public sealed class TrackingControlDllAutoInstall : AssetPostprocessor
    {
        private const string TriedKey = "OGE.TrackingControlDll.Tried";
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
            string[] moved, string[] movedFrom, bool didDomainReload)
        {
            if (!didDomainReload) return;
            if (TrackingControlDll.IsAvailable())
            {
                if (!SessionState.GetBool(TrackingControlDll.InstalledKey, false)) return;
                SessionState.SetBool(TrackingControlDll.InstalledKey, false);
                TrackingControlDll.Reattach();
                return;
            }
            if (SessionState.GetBool(TriedKey, false)) return;
            SessionState.SetBool(TriedKey, true);
            string msg;
            if (TrackingControlDll.TryInstall(out msg)) Debug.Log("[OGE] tracking control DLL: " + msg);
            else Debug.LogWarning("[OGE] tracking control DLL: " + msg);
        }
    }

    public sealed class TrackingControlDllGuard : IVRCSDKBuildRequestedCallback
    {
        public int callbackOrder => -200;
        public bool OnBuildRequested(VRCSDKRequestedBuildType requestedBuildType)
        {
            if (TrackingControlDll.IsAvailable())
            {
                var bad = TrackingControlDll.Reattach();
                if (bad.Count == 0) return true;
                Debug.LogError("[OGE] ビルドを止めました: 体を隠す部品が読めていない Animator があります。Unity を開き直して、もう一度ビルドしてください。 " + string.Join(", ", bad));
                return false;
            }
            string msg;
            bool installed = TrackingControlDll.TryInstall(out msg);
            Debug.LogError(installed
                ? "[OGE] 足りなかった VRCSDK3A.dll を入れました。もう一度ビルドしてください。 " + msg
                : "[OGE] ビルドを止めました: VRCSDK3A.dll が取れません。ネットにつないで、もう一度ビルドしてください。 " + msg);
            return false;
        }
    }
}

