using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace LxMusicSourceManager
{
    public sealed class OnlineSource
    {
        public int Number { get; set; }
        public string Name { get; set; }
        public string VersionText { get; set; }
        public string OriginalUrl { get; set; }
        public string MirrorUrl { get; set; }
        public string State { get; set; }
    }

    public sealed class SourceDownloadNotice
    {
        public OnlineSource Source { get; set; }
        public string State { get; set; }
        public int Completed { get; set; }
        public int Total { get; set; }
    }

    public sealed class FeedResult
    {
        public List<OnlineSource> Sources { get; set; }
        public string Updated { get; set; }
    }

    public sealed class ScriptMeta
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
        public string Homepage { get; set; }
    }

    public sealed class DownloadResult
    {
        public OnlineSource Source { get; set; }
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string Script { get; set; }
        public string Hash { get; set; }
        public ScriptMeta Meta { get; set; }
    }

    public sealed class ManifestEntry
    {
        public string id { get; set; }
        public string metaName { get; set; }
        public string siteName { get; set; }
        public string version { get; set; }
    }

    public sealed class Manifest
    {
        public int version { get; set; }
        public string updatedAt { get; set; }
        public Dictionary<string, ManifestEntry> urls { get; set; }

        public Manifest()
        {
            version = 1;
            urls = new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);
        }
    }

    public sealed class InstalledEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Version { get; set; }
        public string Description { get; set; }
        public string Author { get; set; }
        public bool IsActive { get; set; }
        public bool IsTracked { get; set; }
    }

    public sealed class ChangeSummary
    {
        public List<string> Added = new List<string>();
        public List<string> Updated = new List<string>();
        public List<string> Unchanged = new List<string>();
        public List<string> Skipped = new List<string>();
        public List<string> Warnings = new List<string>();
        public List<string> Backups = new List<string>();
        public Dictionary<DownloadResult, string> ResultStates = new Dictionary<DownloadResult, string>();
        public int Unmatched;
        public int TotalInstalled;
        public bool ActiveChanged;
        public string TargetId;
        public string TargetName;
    }

    public static class LxCore
    {
        public const string SourcePageUrl = "https://lxmusic.app/sources";
        public const int MaxScriptLength = 9000000;
        public const string ManifestFileName = "lx_source_importer.json";
        private const long MaxJsonLength = 64L * 1024L * 1024L;

        private static readonly JavaScriptSerializer Json = CreateSerializer();
        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly Random Rng = new Random();
        private static readonly object RngLock = new object();

        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = (int)MaxJsonLength;
            serializer.RecursionLimit = 100;
            return serializer;
        }

        private static HttpClient CreateHttpClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch
            {
                // 老系统不支持显式 TLS 1.2 时使用系统默认值。
            }
            HttpClientHandler handler = new HttpClientHandler();
            handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            handler.AllowAutoRedirect = true;
            handler.MaxAutomaticRedirections = 10;
            HttpClient client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(25);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) LxSourceDesk/1.4.0");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/javascript,text/plain,*/*");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Cache-Control", "no-cache");
            return client;
        }

        public static bool IsLxMusicRunning()
        {
            try
            {
                return System.Diagnostics.Process.GetProcessesByName("lx-music-desktop").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static string DefaultDataDirectory()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string portableRoot = Path.Combine(local, "Programs", "lx-music-desktop", "portable");
            if (Directory.Exists(portableRoot))
                return Path.Combine(portableRoot, "userData", "LxDatas");
            return Path.Combine(roaming, "lx-music-desktop", "LxDatas");
        }

        public static string NormalizeDataDirectory(string value)
        {
            string dir = Path.GetFullPath(value);
            string[] candidates = new string[]
            {
                dir,
                Path.Combine(dir, "LxDatas"),
                Path.Combine(dir, "userData", "LxDatas")
            };
            foreach (string candidate in candidates)
            {
                if (Directory.Exists(candidate)) return candidate;
            }
            return dir;
        }

        private static string UserApiPath(string dataDir) { return Path.Combine(dataDir, "user_api.json"); }
        private static string ConfigPath(string dataDir) { return Path.Combine(dataDir, "config_v2.json"); }
        private static string ManifestPath(string dataDir) { return Path.Combine(dataDir, ManifestFileName); }

        // ---------- 网页与脚本下载 ----------

        public static async Task<FeedResult> LoadFeedAsync()
        {
            string html = await FetchTextAsync(SourcePageUrl, 3).ConfigureAwait(false);
            return ParseSourceList(html);
        }

        public static FeedResult ParseSourceList(string html)
        {
            string marker = "<div class=\"source-row\">";
            string[] parts = html.Split(new string[] { marker }, StringSplitOptions.None);
            List<OnlineSource> sources = new List<OnlineSource>();
            for (int i = 1; i < parts.Length; i++)
            {
                string row = parts[i];
                int sectionEnd = row.IndexOf("</section>", StringComparison.Ordinal);
                if (sectionEnd >= 0) row = row.Substring(0, sectionEnd);

                Match nameMatch = Regex.Match(row, @"<p class=""source-name"">([\s\S]*?)<span class=""source-ver"">");
                Match versionMatch = Regex.Match(row, @"<span class=""source-ver"">([^<]*)</span>");
                List<string> urls = new List<string>();
                foreach (Match m in Regex.Matches(row, @"data-copy=""([^""]+)"""))
                {
                    string url = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
                    if (Regex.IsMatch(url, @"^https?://", RegexOptions.IgnoreCase) && !urls.Contains(url)) urls.Add(url);
                }
                if (!nameMatch.Success || urls.Count == 0) continue;

                string original = null;
                foreach (string url in urls)
                {
                    if (IsOriginalGithubUrl(url)) { original = url; break; }
                }
                if (original == null) original = urls[urls.Count - 1];
                string mirror = null;
                foreach (string url in urls)
                {
                    if (!string.Equals(url, original, StringComparison.Ordinal)) { mirror = url; break; }
                }

                string name = WebUtility.HtmlDecode(Regex.Replace(nameMatch.Groups[1].Value, @"<[^>]*>", " "));
                name = Regex.Replace(name, @"\s+", " ").Trim();
                sources.Add(new OnlineSource
                {
                    Number = sources.Count + 1,
                    Name = name,
                    VersionText = versionMatch.Success ? WebUtility.HtmlDecode(versionMatch.Groups[1].Value).Trim() : "",
                    OriginalUrl = original,
                    MirrorUrl = mirror ?? ""
                });
            }
            if (sources.Count == 0) throw new Exception("没有从页面解析到音源列表（页面结构可能已更新）");
            Match updatedMatch = Regex.Match(html, @"更新时间[\s\S]{0,120}?(\d{4}-\d{2}-\d{2})");
            return new FeedResult
            {
                Sources = sources,
                Updated = updatedMatch.Success ? updatedMatch.Groups[1].Value : ""
            };
        }

        private static bool IsOriginalGithubUrl(string url)
        {
            try
            {
                Uri uri = new Uri(url);
                if (string.Equals(uri.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase)) return true;
                return string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
                    && Regex.IsMatch(uri.AbsolutePath, @"/(raw|blob)/", RegexOptions.IgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string DescribeHttpError(Exception error)
        {
            if (error == null) return "未知错误";
            if (error is TaskCanceledException || error is OperationCanceledException) return "请求超时";
            Exception innermost = error;
            while (innermost.InnerException != null) innermost = innermost.InnerException;
            string detail = innermost.Message;
            if (detail != null && detail.Contains("安全包中没有可用的凭证"))
                return "TLS 初始化失败（安全包中没有可用的凭证）。请从 Windows 文件资源管理器双击启动本程序，不要从受限终端启动";
            if (innermost != error && !string.IsNullOrEmpty(detail)) return "网络请求失败：" + detail;
            return error.Message;
        }

        private static async Task<string> FetchTextAsync(string url, int attempts)
        {
            Exception last = null;
            for (int attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    using (CancellationTokenSource cts = new CancellationTokenSource(20000))
                    using (HttpResponseMessage response = await Http.GetAsync(url, HttpCompletionOption.ResponseContentRead, cts.Token).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode) throw new Exception("HTTP " + (int)response.StatusCode);
                        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    }
                }
                catch (Exception error)
                {
                    last = error;
                }
                if (attempt < attempts) await Task.Delay(700 * attempt).ConfigureAwait(false);
            }
            throw new Exception(DescribeHttpError(last));
        }

        public static async Task<DownloadResult> DownloadOneAsync(OnlineSource source, bool preferMirror)
        {
            List<string> urls = new List<string>();
            if (preferMirror && !string.IsNullOrEmpty(source.MirrorUrl)) urls.Add(source.MirrorUrl);
            if (!string.IsNullOrEmpty(source.OriginalUrl)) urls.Add(source.OriginalUrl);
            if (!preferMirror && !string.IsNullOrEmpty(source.MirrorUrl)) urls.Add(source.MirrorUrl);

            List<string> errors = new List<string>();
            foreach (string url in urls)
            {
                try
                {
                    string script = await FetchTextAsync(url, 2).ConfigureAwait(false);
                    if (string.IsNullOrEmpty(script) || script.Trim().Length == 0) throw new Exception("内容为空");
                    if (script.Length > MaxScriptLength) throw new Exception("脚本过大（" + script.Length + " 字符）");
                    ScriptMeta meta = ParseScriptInfo(script);
                    return new DownloadResult
                    {
                        Source = source,
                        Ok = true,
                        Script = script,
                        Hash = Sha256Hex(script),
                        Meta = meta
                    };
                }
                catch (Exception error)
                {
                    string host = url;
                    try { host = new Uri(url).Host; } catch { }
                    string message = error.Message;
                    if (message == null) message = "未知错误";
                    errors.Add(host + "：" + message);
                }
            }
            return new DownloadResult
            {
                Source = source,
                Ok = false,
                Error = string.Join("；", errors.ToArray())
            };
        }

        public static async Task<List<DownloadResult>> DownloadManyAsync(IList<OnlineSource> sources, IProgress<int> progress, bool preferMirror)
        {
            return await DownloadManyAsync(sources, progress, preferMirror, null).ConfigureAwait(false);
        }

        public static async Task<List<DownloadResult>> DownloadManyAsync(IList<OnlineSource> sources, IProgress<int> progress, bool preferMirror, IProgress<SourceDownloadNotice> notices)
        {
            SemaphoreSlim gate = new SemaphoreSlim(6);
            List<Task<DownloadResult>> tasks = new List<Task<DownloadResult>>();
            int completed = 0;
            int total = sources == null ? 0 : sources.Count;
            foreach (OnlineSource item in sources)
            {
                OnlineSource source = item;
                tasks.Add(Task.Run(async () =>
                {
                    await gate.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        if (notices != null)
                        {
                            notices.Report(new SourceDownloadNotice
                            {
                                Source = source,
                                State = "正在下载",
                                Completed = Thread.VolatileRead(ref completed),
                                Total = total
                            });
                        }
                        DownloadResult result = await DownloadOneAsync(source, preferMirror).ConfigureAwait(false);
                        int done = Interlocked.Increment(ref completed);
                        if (progress != null) progress.Report(1);
                        if (notices != null)
                        {
                            notices.Report(new SourceDownloadNotice
                            {
                                Source = source,
                                State = result != null && result.Ok ? "下载完成" : "下载失败",
                                Completed = done,
                                Total = total
                            });
                        }
                        return result;
                    }
                    finally
                    {
                        gate.Release();
                    }
                }));
            }
            DownloadResult[] all = await Task.WhenAll(tasks).ConfigureAwait(false);
            return new List<DownloadResult>(all);
        }

        // ---------- 脚本元数据、哈希、Zlib ----------

        public static ScriptMeta ParseScriptInfo(string script)
        {
            Match comment = Regex.Match(script ?? "", @"^/\*[\S\s]+?\*/");
            if (!comment.Success) throw new Exception("不是有效的 LX Music 自定义源（开头缺少 /* ... */ 元数据注释）");

            Dictionary<string, int> limits = new Dictionary<string, int>
            {
                { "name", 24 }, { "description", 36 }, { "author", 56 }, { "homepage", 1024 }, { "version", 36 }
            };
            Dictionary<string, string> found = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in Regex.Split(comment.Value, @"\r?\n"))
            {
                Match m = Regex.Match(line, @"^\s?\*\s?@(\w+)\s(.+)$");
                if (!m.Success) continue;
                string key = m.Groups[1].Value;
                if (!limits.ContainsKey(key)) continue;
                found[key] = m.Groups[2].Value.Trim();
            }
            ScriptMeta meta = new ScriptMeta();
            foreach (KeyValuePair<string, int> item in limits)
            {
                string value;
                if (!found.TryGetValue(item.Key, out value) || value == null) value = "";
                if (value.Length > item.Value) value = value.Substring(0, item.Value) + "...";
                if (item.Key == "name") meta.Name = value;
                else if (item.Key == "description") meta.Description = value;
                else if (item.Key == "author") meta.Author = value;
                else if (item.Key == "homepage") meta.Homepage = value;
                else if (item.Key == "version") meta.Version = value;
            }
            if (string.IsNullOrEmpty(meta.Name)) meta.Name = "[未在脚本中声明名称的音源]";
            return meta;
        }

        public static string Sha256Hex(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            for (int i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % 65521;
                b = (b + a) % 65521;
            }
            return (b << 16) | a;
        }

        private static byte[] ZlibCompress(byte[] data)
        {
            using (MemoryStream output = new MemoryStream())
            {
                output.WriteByte(0x78);
                output.WriteByte(0x9C);
                using (DeflateStream deflate = new DeflateStream(output, CompressionMode.Compress, true))
                {
                    deflate.Write(data, 0, data.Length);
                }
                uint adler = Adler32(data);
                output.WriteByte((byte)(adler >> 24));
                output.WriteByte((byte)(adler >> 16));
                output.WriteByte((byte)(adler >> 8));
                output.WriteByte((byte)adler);
                return output.ToArray();
            }
        }

        private static byte[] ZlibDecompress(byte[] data)
        {
            if (data == null || data.Length < 6) throw new Exception("压缩数据长度不足");
            using (MemoryStream input = new MemoryStream(data, 2, data.Length - 6, false))
            using (DeflateStream deflate = new DeflateStream(input, CompressionMode.Decompress))
            using (MemoryStream output = new MemoryStream())
            {
                deflate.CopyTo(output);
                return output.ToArray();
            }
        }

        public static string EncodeStoredScript(string script)
        {
            return "gz_" + Convert.ToBase64String(ZlibCompress(Encoding.UTF8.GetBytes(script)));
        }

        public static string DecodeStoredScript(string stored)
        {
            if (stored == null) return null;
            try
            {
                if (stored.StartsWith("gz_", StringComparison.Ordinal))
                    return Encoding.UTF8.GetString(ZlibDecompress(Convert.FromBase64String(stored.Substring(3))));
                return stored;
            }
            catch
            {
                return null;
            }
        }

        // ---------- JSON、清单与备份 ----------

        private static Dictionary<string, object> ReadJsonDictionary(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            Dictionary<string, object> data = Json.Deserialize<Dictionary<string, object>>(text.TrimStart('\uFEFF'));
            if (data == null) throw new Exception(Path.GetFileName(path) + " 不是有效的 JSON 对象");
            return data;
        }

        private static string Str(Dictionary<string, object> dict, string key)
        {
            object value;
            if (dict == null || !dict.TryGetValue(key, out value) || value == null) return "";
            return Convert.ToString(value);
        }

        private static Manifest LoadManifest(string path)
        {
            if (!File.Exists(path)) return new Manifest();
            try
            {
                Manifest manifest = Json.Deserialize<Manifest>(File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF'));
                if (manifest == null) return new Manifest();
                if (manifest.urls == null) manifest.urls = new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);
                manifest.version = 1;
                return manifest;
            }
            catch
            {
                return new Manifest();
            }
        }

        private static void SaveManifest(string path, Manifest manifest)
        {
            manifest.version = 1;
            manifest.updatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            WriteJsonAtomic(path, manifest);
        }

        private static void WriteJsonAtomic(string path, object value)
        {
            string json = Json.Serialize(value);
            string tmp = path + ".tmp-" + System.Diagnostics.Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            try
            {
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null, true); }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(path);
                        File.Move(tmp, path);
                    }
                }
                else File.Move(tmp, path);
            }
            finally
            {
                if (File.Exists(tmp))
                {
                    try { File.Delete(tmp); } catch { }
                }
            }
        }

        private static string Timestamp()
        {
            return DateTime.Now.ToString("yyyyMMdd-HHmmss");
        }

        private static string BackupFile(string path, string stamp)
        {
            string backup = path + ".bak-" + stamp;
            int n = 2;
            while (File.Exists(backup)) backup = path + ".bak-" + stamp + "-" + (n++);
            File.Copy(path, backup, false);
            return backup;
        }

        private static void RecordManifestMapping(Manifest manifest, string url, Dictionary<string, object> api, string siteName)
        {
            if (string.IsNullOrEmpty(url) || api == null) return;
            string id = Str(api, "id");
            if (string.IsNullOrEmpty(id)) return;
            foreach (string key in manifest.urls.Keys.ToList())
            {
                ManifestEntry old;
                if (key != url && manifest.urls.TryGetValue(key, out old) && old != null && old.id == id)
                    manifest.urls.Remove(key);
            }
            manifest.urls[url] = new ManifestEntry
            {
                id = id,
                metaName = Str(api, "name"),
                siteName = string.IsNullOrEmpty(siteName) ? Str(api, "name") : siteName,
                version = Str(api, "version")
            };
        }

        private static void ApplyMeta(Dictionary<string, object> api, DownloadResult item)
        {
            api["name"] = item.Meta.Name ?? "";
            api["description"] = item.Meta.Description ?? "";
            api["version"] = item.Meta.Version ?? "";
            api["author"] = item.Meta.Author ?? "";
            api["homepage"] = item.Meta.Homepage ?? "";
            api["script"] = EncodeStoredScript(item.Script);
        }

        private static string NewApiId(HashSet<string> taken)
        {
            while (true)
            {
                int random;
                lock (RngLock) random = Rng.Next(100, 1000);
                long ms = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                string id = "user_api_" + random + "_" + ms.ToString();
                if (!taken.Contains(id))
                {
                    taken.Add(id);
                    return id;
                }
                Thread.Sleep(1);
            }
        }

        // ---------- 读取与导入 ----------

        public static string ReadActiveId(string dataDir)
        {
            string path = ConfigPath(dataDir);
            if (!File.Exists(path)) return "";
            try
            {
                Dictionary<string, object> root = ReadJsonDictionary(path);
                object settingObj;
                if (!root.TryGetValue("setting", out settingObj)) return "";
                Dictionary<string, object> setting = settingObj as Dictionary<string, object>;
                if (setting == null) return "";
                return Str(setting, "common.apiSource");
            }
            catch
            {
                return "";
            }
        }

        public static List<InstalledEntry> GetInstalled(string dataDir)
            {
            List<InstalledEntry> result = new List<InstalledEntry>();
            string apiPath = UserApiPath(dataDir);
            if (!File.Exists(apiPath)) return result;
            Dictionary<string, object> root = ReadJsonDictionary(apiPath);
            object arrObj;
            if (!root.TryGetValue("userApis", out arrObj) || arrObj == null) return result;
            IList apis = arrObj as IList;
            if (apis == null) throw new Exception("user_api.json 的 userApis 不是数组");
            string active = ReadActiveId(dataDir);
            Manifest manifest = LoadManifest(ManifestPath(dataDir));
            HashSet<string> tracked = new HashSet<string>(StringComparer.Ordinal);
            foreach (ManifestEntry entry in manifest.urls.Values)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id)) tracked.Add(entry.id);
            }
            for (int i = 0; i < apis.Count; i++)
            {
                Dictionary<string, object> api = apis[i] as Dictionary<string, object>;
                if (api == null) continue;
                string id = Str(api, "id");
                result.Add(new InstalledEntry
                {
                    Id = id,
                    Name = Str(api, "name"),
                    Version = Str(api, "version"),
                    Description = Str(api, "description"),
                    Author = Str(api, "author"),
                    IsActive = !string.IsNullOrEmpty(active) && active == id,
                    IsTracked = tracked.Contains(id)
                });
            }
            return result;
        }

        public static string GetOriginalUrlForInstalledSource(string dataDir, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Manifest manifest = LoadManifest(ManifestPath(dataDir));
            foreach (KeyValuePair<string, ManifestEntry> pair in manifest.urls)
            {
                if (pair.Value == null || pair.Value.id != id) continue;
                Uri uri;
                if (!Uri.TryCreate(pair.Key, UriKind.Absolute, out uri)) continue;
                if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) continue;
                return pair.Key;
            }
            return null;
        }

        public static ChangeSummary ImportDownloaded(
            string dataDir,
            IList<DownloadResult> downloaded,
            bool setLastActive,
            Func<List<DownloadResult>, bool> confirmUpdate)
        {
            ChangeSummary summary = new ChangeSummary();
            List<DownloadResult> ok = new List<DownloadResult>();
            foreach (DownloadResult item in downloaded)
            {
                if (item != null && item.Ok) ok.Add(item);
            }
            if (ok.Count == 0) return summary;

            string apiPath = UserApiPath(dataDir);
            Dictionary<string, object> root;
            IList apis;
            if (File.Exists(apiPath))
            {
                root = ReadJsonDictionary(apiPath);
                object arrObj;
                if (!root.TryGetValue("userApis", out arrObj) || arrObj == null)
                {
                    apis = new ArrayList();
                    root["userApis"] = apis;
                }
                else
                {
                    apis = arrObj as IList;
                    if (apis == null) throw new Exception("user_api.json 的 userApis 不是数组，未修改文件");
                }
            }
            else
            {
                root = new Dictionary<string, object>();
                apis = new ArrayList();
                root["userApis"] = apis;
            }

            Manifest manifest = LoadManifest(ManifestPath(dataDir));
            Dictionary<string, int> byHash = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> byName = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> byId = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> takenIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < apis.Count; i++)
            {
                Dictionary<string, object> api = apis[i] as Dictionary<string, object>;
                if (api == null) continue;
                string id = Str(api, "id");
                if (!string.IsNullOrEmpty(id)) { byId[id] = i; takenIds.Add(id); }
                string name = Str(api, "name");
                if (!string.IsNullOrEmpty(name) && !byName.ContainsKey(name)) byName[name] = i;
                string raw = DecodeStoredScript(Str(api, "script"));
                if (raw != null) byHash[Sha256Hex(raw)] = i;
            }

            List<DownloadResult> conflicts = new List<DownloadResult>();
            foreach (DownloadResult item in ok)
            {
                if (byHash.ContainsKey(item.Hash)) continue;
                if (byName.ContainsKey(item.Meta.Name)) conflicts.Add(item);
            }
            bool updateConflicts = conflicts.Count > 0 && confirmUpdate != null && confirmUpdate(conflicts);

            string lastId = null;
            string lastName = null;
            int changedCount = 0;
            foreach (DownloadResult item in ok)
            {
                int foundIndex;
                if (byHash.TryGetValue(item.Hash, out foundIndex))
                {
                    Dictionary<string, object> same = apis[foundIndex] as Dictionary<string, object>;
                    RecordManifestMapping(manifest, item.Source.OriginalUrl, same, item.Source.Name);
                    summary.Unchanged.Add(item.Meta.Name);
                    summary.ResultStates[item] = "已存在（内容相同）";
                    continue;
                }

                if (byName.TryGetValue(item.Meta.Name, out foundIndex))
                {
                    if (!updateConflicts)
                    {
                        summary.Skipped.Add(item.Meta.Name);
                        summary.ResultStates[item] = "已跳过（同名旧版本）";
                        continue;
                    }
                    Dictionary<string, object> existing = apis[foundIndex] as Dictionary<string, object>;
                    string oldVersion = Str(existing, "version");
                    ApplyMeta(existing, item);
                    string changedId = Str(existing, "id");
                    RecordManifestMapping(manifest, item.Source.OriginalUrl, existing, item.Source.Name);
                    byHash[item.Hash] = foundIndex;
                    summary.Updated.Add(item.Meta.Name + "：" + (string.IsNullOrEmpty(oldVersion) ? "无版本号" : oldVersion) + " → " + (string.IsNullOrEmpty(item.Meta.Version) ? "无版本号" : item.Meta.Version));
                    lastId = changedId;
                    lastName = item.Meta.Name;
                    summary.ResultStates[item] = "已更新";
                    changedCount++;
                    continue;
                }

                string newId = NewApiId(takenIds);
                Dictionary<string, object> added = new Dictionary<string, object>();
                added["id"] = newId;
                added["name"] = item.Meta.Name;
                added["description"] = item.Meta.Description ?? "";
                added["version"] = item.Meta.Version ?? "";
                added["author"] = item.Meta.Author ?? "";
                added["homepage"] = item.Meta.Homepage ?? "";
                added["allowShowUpdateAlert"] = true;
                added["script"] = EncodeStoredScript(item.Script);
                apis.Add(added);
                int newIndex = apis.Count - 1;
                byId[newId] = newIndex;
                byName[item.Meta.Name] = newIndex;
                byHash[item.Hash] = newIndex;
                RecordManifestMapping(manifest, item.Source.OriginalUrl, added, item.Source.Name);
                summary.Added.Add(item.Meta.Name + (string.IsNullOrEmpty(item.Meta.Version) ? "" : "  [" + item.Meta.Version + "]"));
                lastId = newId;
                lastName = item.Meta.Name;
                summary.ResultStates[item] = "已新增";
                changedCount++;
            }

            // 清理已移除音源的过期映射。
            HashSet<string> validIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < apis.Count; i++)
            {
                Dictionary<string, object> api = apis[i] as Dictionary<string, object>;
                if (api != null) { string id = Str(api, "id"); if (id != "") validIds.Add(id); }
            }
            foreach (string key in manifest.urls.Keys.ToList())
            {
                ManifestEntry entry = manifest.urls[key];
                if (entry == null || string.IsNullOrEmpty(entry.id) || !validIds.Contains(entry.id)) manifest.urls.Remove(key);
            }

            if (changedCount > 0)
            {
                string stamp = Timestamp();
                if (File.Exists(apiPath)) summary.Backups.Add(BackupFile(apiPath, stamp));
                WriteJsonAtomic(apiPath, root);
                if (setLastActive && !string.IsNullOrEmpty(lastId))
                {
                    try { ActivateInternal(dataDir, lastId, summary, null); }
                    catch (Exception error) { summary.Warnings.Add("音源已导入，但设置当前音源失败：" + error.Message); }
                }
            }
            try { SaveManifest(ManifestPath(dataDir), manifest); }
            catch (Exception error) { summary.Warnings.Add("追踪清单写入失败：" + error.Message); }
            summary.TotalInstalled = apis.Count;
            summary.TargetId = lastId;
            summary.TargetName = lastName;
            return summary;
        }

        public static ChangeSummary UpdateExisting(string dataDir, IList<DownloadResult> downloaded)
        {
            ChangeSummary summary = new ChangeSummary();
            string apiPath = UserApiPath(dataDir);
            if (!File.Exists(apiPath)) throw new Exception("找不到 user_api.json，尚没有已安装音源");
            Dictionary<string, object> root = ReadJsonDictionary(apiPath);
            object arrObj;
            if (!root.TryGetValue("userApis", out arrObj) || !(arrObj is IList))
                throw new Exception("user_api.json 的 userApis 不是数组，未修改文件");
            IList apis = (IList)arrObj;
            Manifest manifest = LoadManifest(ManifestPath(dataDir));

            Dictionary<string, int> byId = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> byName = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < apis.Count; i++)
            {
                Dictionary<string, object> api = apis[i] as Dictionary<string, object>;
                if (api == null) continue;
                string id = Str(api, "id");
                if (!string.IsNullOrEmpty(id)) byId[id] = i;
                string name = Str(api, "name");
                if (!string.IsNullOrEmpty(name) && !byName.ContainsKey(name)) byName[name] = i;
            }

            HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal);
            List<DownloadResult> updatedItems = new List<DownloadResult>();
            int changedCount = 0;
            foreach (DownloadResult item in downloaded)
            {
                if (item == null || !item.Ok) continue;
                int index = -1;
                ManifestEntry mapped;
                if (manifest.urls.TryGetValue(item.Source.OriginalUrl, out mapped) && mapped != null && !string.IsNullOrEmpty(mapped.id))
                {
                    int mappedIndex;
                    if (byId.TryGetValue(mapped.id, out mappedIndex)) index = mappedIndex;
                }
                if (index < 0)
                {
                    int nameIndex;
                    if (byName.TryGetValue(item.Meta.Name, out nameIndex)) index = nameIndex;
                }
                if (index < 0)
                {
                    summary.Unmatched++;
                    summary.ResultStates[item] = "未安装（不自动新增）";
                    continue;
                }
                Dictionary<string, object> api = apis[index] as Dictionary<string, object>;
                if (api == null) continue;
                string id = Str(api, "id");
                if (!string.IsNullOrEmpty(id))
                {
                    if (claimed.Contains(id))
                    {
                        summary.ResultStates[item] = "已跳过（重复匹配）";
                        continue;
                    }
                    claimed.Add(id);
                }

                string raw = DecodeStoredScript(Str(api, "script"));
                if (raw != null && Sha256Hex(raw) == item.Hash)
                {
                    RecordManifestMapping(manifest, item.Source.OriginalUrl, api, item.Source.Name);
                    summary.Unchanged.Add(Str(api, "name"));
                    summary.ResultStates[item] = "已是最新";
                    continue;
                }
                string oldVersion = Str(api, "version");
                ApplyMeta(api, item);
                RecordManifestMapping(manifest, item.Source.OriginalUrl, api, item.Source.Name);
                summary.Updated.Add(item.Meta.Name + "：" + (string.IsNullOrEmpty(oldVersion) ? "无版本号" : oldVersion) + " → " + (string.IsNullOrEmpty(item.Meta.Version) ? "无版本号" : item.Meta.Version));
                updatedItems.Add(item);
                summary.ResultStates[item] = "已更新";
                changedCount++;
            }

            foreach (string key in manifest.urls.Keys.ToList())
            {
                ManifestEntry entry = manifest.urls[key];
                if (entry == null || string.IsNullOrEmpty(entry.id) || !byId.ContainsKey(entry.id)) manifest.urls.Remove(key);
            }
            try { SaveManifest(ManifestPath(dataDir), manifest); }
            catch (Exception error) { summary.Warnings.Add("追踪清单写入失败：" + error.Message); }
            if (changedCount > 0)
            {
                string stamp = Timestamp();
                summary.Backups.Add(BackupFile(apiPath, stamp));
                WriteJsonAtomic(apiPath, root);
            }
            summary.TotalInstalled = apis.Count;
            return summary;
        }

        private static bool ActivateInternal(string dataDir, string id, ChangeSummary summary, string stamp)
        {
            string path = ConfigPath(dataDir);
            if (!File.Exists(path))
            {
                summary.Warnings.Add("找不到 config_v2.json，无法自动设置当前音源");
                return false;
            }
            Dictionary<string, object> root = ReadJsonDictionary(path);
            object settingObj;
            if (!root.TryGetValue("setting", out settingObj) || !(settingObj is Dictionary<string, object>))
            {
                summary.Warnings.Add("config_v2.json 缺少 setting 对象，无法自动设置当前音源");
                return false;
            }
            Dictionary<string, object> setting = (Dictionary<string, object>)settingObj;
            string current = Str(setting, "common.apiSource");
            if (current == id) return true;
            if (stamp == null) stamp = Timestamp();
            summary.Backups.Add(BackupFile(path, stamp));
            setting["common.apiSource"] = id;
            WriteJsonAtomic(path, root);
            summary.ActiveChanged = true;
            return true;
        }

        public static ChangeSummary SetActive(string dataDir, string id)
        {
            ChangeSummary summary = new ChangeSummary();
            ActivateInternal(dataDir, id, summary, null);
            return summary;
        }

        public static ChangeSummary RemoveInstalled(string dataDir, string id)
        {
            if (string.IsNullOrEmpty(id)) throw new Exception("音源 ID 为空，未删除任何文件");
            string apiPath = UserApiPath(dataDir);
            if (!File.Exists(apiPath)) throw new Exception("找不到 user_api.json，尚没有已安装音源");

            Dictionary<string, object> root = ReadJsonDictionary(apiPath);
            object arrObj;
            if (!root.TryGetValue("userApis", out arrObj) || arrObj == null)
                throw new Exception("user_api.json 缺少 userApis，未修改文件");
            IList apis = arrObj as IList;
            if (apis == null) throw new Exception("user_api.json 的 userApis 不是数组，未修改文件");

            int index = -1;
            string name = "";
            for (int i = 0; i < apis.Count; i++)
            {
                Dictionary<string, object> api = apis[i] as Dictionary<string, object>;
                if (api == null || Str(api, "id") != id) continue;
                index = i;
                name = Str(api, "name");
                break;
            }
            if (index < 0) throw new Exception("没有找到这个已安装音源，未修改文件");

            ChangeSummary summary = new ChangeSummary();
            string stamp = Timestamp();
            summary.Backups.Add(BackupFile(apiPath, stamp));
            apis.RemoveAt(index);
            WriteJsonAtomic(apiPath, root);

            try
            {
                string manifestPath = ManifestPath(dataDir);
                Manifest manifest = LoadManifest(manifestPath);
                bool manifestChanged = false;
                foreach (string key in manifest.urls.Keys.ToList())
                {
                    ManifestEntry entry = manifest.urls[key];
                    if (entry == null || entry.id == id)
                    {
                        manifest.urls.Remove(key);
                        manifestChanged = true;
                    }
                }
                if (manifestChanged) SaveManifest(manifestPath, manifest);
            }
            catch (Exception error)
            {
                summary.Warnings.Add("音源已删除，但追踪清单更新失败：" + error.Message);
            }

            if (ReadActiveId(dataDir) == id)
            {
                try
                {
                    string configPath = ConfigPath(dataDir);
                    if (!File.Exists(configPath))
                    {
                        summary.Warnings.Add("已删除当前音源，但找不到 config_v2.json，无法清除当前音源设置");
                    }
                    else
                    {
                        Dictionary<string, object> config = ReadJsonDictionary(configPath);
                        object settingObj;
                        if (!config.TryGetValue("setting", out settingObj) || !(settingObj is Dictionary<string, object>))
                        {
                            summary.Warnings.Add("已删除当前音源，但 config_v2.json 缺少 setting，无法清除当前音源设置");
                        }
                        else
                        {
                            Dictionary<string, object> setting = (Dictionary<string, object>)settingObj;
                            summary.Backups.Add(BackupFile(configPath, stamp));
                            setting["common.apiSource"] = "";
                            WriteJsonAtomic(configPath, config);
                            summary.ActiveChanged = true;
                        }
                    }
                }
                catch (Exception error)
                {
                    summary.Warnings.Add("音源已删除，但清除当前音源设置失败：" + error.Message);
                }
            }

            summary.TargetId = id;
            summary.TargetName = name;
            summary.TotalInstalled = apis.Count;
            return summary;
        }

        // ---------- LX Music 安装检测、下载与静默安装 ----------

        private const string LxMusicLatestReleaseUrl = "https://github.com/lyswhut/lx-music-desktop/releases/latest";
        private const string LxMusicRepositoryUrl = "https://github.com/lyswhut/lx-music-desktop";
        private const long MinLxMusicInstallerBytes = 30L * 1024L * 1024L;
        private const string InstallerUrlEnvironmentVariable = "LX_MUSIC_INSTALLER_URL";
        private const string InstallerUrlConfigFileName = "lx-music-installer-url.txt";

        public static string FindLxMusicExe()
        {
            List<string> candidates = new List<string>();
            string configured = Environment.GetEnvironmentVariable("LX_MUSIC_EXE");
            if (!string.IsNullOrEmpty(configured)) candidates.Add(configured);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            candidates.Add(Path.Combine(local, "Programs", "lx-music-desktop", "lx-music-desktop.exe"));
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            if (!string.IsNullOrEmpty(pf)) candidates.Add(Path.Combine(pf, "lx-music-desktop", "lx-music-desktop.exe"));
            string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            if (!string.IsNullOrEmpty(pf86)) candidates.Add(Path.Combine(pf86, "lx-music-desktop", "lx-music-desktop.exe"));
            foreach (string candidate in candidates)
            {
                try { if (File.Exists(candidate)) return candidate; }
                catch { }
            }
            return null;
        }

        private static string LxMusicUpdaterPendingDir()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(local, "lx-music-desktop-updater", "pending");
        }

        private static bool IsValidLxMusicInstaller(string path)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length < MinLxMusicInstallerBytes) return false;
                using (FileStream stream = File.OpenRead(path))
                {
                    int first = stream.ReadByte();
                    int second = stream.ReadByte();
                    return first == 'M' && second == 'Z';
                }
            }
            catch { return false; }
        }

        public static string FindCachedLxMusicInstaller()
        {
            try
            {
                string dir = LxMusicUpdaterPendingDir();
                if (!Directory.Exists(dir)) return null;
                foreach (string path in Directory.GetFiles(dir, "lx-music-desktop-*-x64-Setup.exe").OrderByDescending(delegate(string p) { return File.GetLastWriteTimeUtc(p); }))
                {
                    if (IsValidLxMusicInstaller(path)) return path;
                }
            }
            catch { }
            return null;
        }

        public static string ExtractLatestLxMusicTag(Uri releaseUri)
        {
            if (releaseUri == null) throw new Exception("无法解析 LX Music 最新版本地址");
            string[] segments = releaseUri.AbsolutePath.TrimEnd('/').Split('/');
            if (segments.Length < 2 || segments[segments.Length - 2] != "tag")
                throw new Exception("无法从 LX Music 发布页地址解析版本号：" + releaseUri);
            return Uri.UnescapeDataString(segments[segments.Length - 1]);
        }

        public static string FindLxMusicInstallerUrlInAssets(string assetsHtml)
        {
            if (string.IsNullOrEmpty(assetsHtml)) throw new Exception("官方发布页返回了空内容");
            foreach (Match match in Regex.Matches(assetsHtml, @"href=""([^""]+)"""))
            {
                string href = WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
                if (!Regex.IsMatch(href, @"/lyswhut/lx-music-desktop/releases/download/[^/]+/lx-music-desktop-v[^/]+-x64-Setup\.exe$", RegexOptions.IgnoreCase)) continue;
                if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || href.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return href;
                return "https://github.com" + (href.StartsWith("/", StringComparison.Ordinal) ? href : "/" + href);
            }
            throw new Exception("没有在 LX Music 官方发布页找到 Windows x64 安装包");
        }

        public static string GetConfiguredInstallerUrl()
        {
            try
            {
                string env = Environment.GetEnvironmentVariable(InstallerUrlEnvironmentVariable);
                if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
                List<string> dirs = new List<string>();
                try
                {
                    string location = typeof(LxCore).Assembly.Location;
                    if (!string.IsNullOrEmpty(location)) dirs.Add(Path.GetDirectoryName(location));
                }
                catch { }
                try { dirs.Add(AppDomain.CurrentDomain.BaseDirectory); } catch { }
                try { dirs.Add(Directory.GetCurrentDirectory()); } catch { }
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string dir in dirs)
                {
                    if (string.IsNullOrEmpty(dir) || !seen.Add(dir)) continue;
                    string path = Path.Combine(dir, InstallerUrlConfigFileName);
                    if (!File.Exists(path)) continue;
                    foreach (string raw in File.ReadAllLines(path))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                        return line;
                    }
                }
            }
            catch { }
            return null;
        }

        public static string FindGiteeInstallerUrlInReleaseJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new Exception("Gitee Release 返回了空内容");
            object parsed;
            try { parsed = Json.DeserializeObject(json); }
            catch (Exception error) { throw new Exception("无法解析 Gitee Release 信息：" + error.Message); }
            Dictionary<string, object> release = parsed as Dictionary<string, object>;
            if (release == null) throw new Exception("Gitee Release 返回格式不正确");
            object assetsObject;
            IList assets = release.TryGetValue("assets", out assetsObject) ? assetsObject as IList : null;
            if (assets != null)
            {
                foreach (object item in assets)
                {
                    Dictionary<string, object> asset = item as Dictionary<string, object>;
                    if (asset == null) continue;
                    string name = Str(asset, "name");
                    if (!Regex.IsMatch(name ?? "", @"-x64-Setup\.exe$", RegexOptions.IgnoreCase)) continue;
                    string url = Str(asset, "browser_download_url");
                    if (string.IsNullOrEmpty(url)) url = Str(asset, "download_url");
                    if (string.IsNullOrEmpty(url)) url = Str(asset, "url");
                    if (string.IsNullOrEmpty(url)) continue;
                    if (url.StartsWith("/", StringComparison.Ordinal)) url = "https://gitee.com" + url;
                    return url;
                }
            }
            throw new Exception("Gitee Release 中没有找到 Windows x64 Setup.exe 安装包");
        }

        public static async Task<string> ResolveConfiguredInstallerUrlAsync(string configuredUrl)
        {
            if (string.IsNullOrWhiteSpace(configuredUrl)) throw new Exception("Gitee 安装包地址为空");
            Uri uri;
            if (!Uri.TryCreate(configuredUrl.Trim(), UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new Exception("Gitee 安装包地址无效：" + configuredUrl);
            string host = uri.Host ?? "";
            if (!host.Equals("gitee.com", StringComparison.OrdinalIgnoreCase) &&
                !host.EndsWith(".gitee.com", StringComparison.OrdinalIgnoreCase))
                throw new Exception("自定义安装包地址必须是 gitee.com 链接，当前地址：" + uri);
            if (uri.AbsolutePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return uri.AbsoluteUri;
            string[] segments = uri.AbsolutePath.Trim('/').Split('/');
            if (segments.Length < 2 || string.IsNullOrEmpty(segments[0]) || string.IsNullOrEmpty(segments[1]))
                throw new Exception("无法从 Gitee 地址解析仓库，请提供 Release 页面或 Setup.exe 直链：" + uri);
            string api = "https://gitee.com/api/v5/repos/" + Uri.EscapeDataString(segments[0]) + "/" + Uri.EscapeDataString(segments[1]);
            string tag = null;
            for (int i = 0; i + 2 < segments.Length; i++)
            {
                if (segments[i] == "releases" && segments[i + 1] == "tag")
                {
                    tag = Uri.UnescapeDataString(segments[i + 2]);
                    break;
                }
            }
            string endpoint = tag == null ? api + "/releases/latest" : api + "/releases/tags/" + Uri.EscapeDataString(tag);
            string json = await FetchTextAsync(endpoint, 2).ConfigureAwait(false);
            return FindGiteeInstallerUrlInReleaseJson(json);
        }

        public static async Task<string> GetLatestLxMusicInstallerUrlAsync()
        {
            string configured = GetConfiguredInstallerUrl();
            if (!string.IsNullOrEmpty(configured))
                return await ResolveConfiguredInstallerUrlAsync(configured).ConfigureAwait(false);
            using (HttpResponseMessage response = await Http.GetAsync(LxMusicLatestReleaseUrl, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode) throw new Exception("查询 LX Music 最新版本失败：HTTP " + (int)response.StatusCode);
                if (response.RequestMessage == null || response.RequestMessage.RequestUri == null) throw new Exception("无法获取 LX Music 最新版本地址");
                string tag = ExtractLatestLxMusicTag(response.RequestMessage.RequestUri);
                string assetsUrl = LxMusicRepositoryUrl + "/releases/expanded_assets/" + Uri.EscapeDataString(tag);
                string html = await FetchTextAsync(assetsUrl, 2).ConfigureAwait(false);
                return FindLxMusicInstallerUrlInAssets(html);
            }
        }

        public static async Task DownloadLxMusicInstallerAsync(string url, string destinationPath, IProgress<string> progress)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(destinationPath)) throw new Exception("下载地址或保存路径为空");
            if (IsValidLxMusicInstaller(destinationPath)) return;
            string directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string partPath = destinationPath + ".part-" + Guid.NewGuid().ToString("N");
            try
            {
                HttpClientHandler handler = new HttpClientHandler();
                handler.AllowAutoRedirect = true;
                handler.AutomaticDecompression = DecompressionMethods.None;
                using (HttpClient client = new HttpClient(handler))
                {
                    client.Timeout = Timeout.InfiniteTimeSpan;
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) LxSourceDesk/1.4.0");
                    using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMinutes(20)))
                    {
                    if (progress != null) progress.Report("正在连接 LX Music 下载地址…");
                    using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode) throw new Exception("下载 LX Music 安装包失败：HTTP " + (int)response.StatusCode);
                        long total = response.Content.Headers.ContentLength ?? -1;
                        long received = 0;
                        long lastReported = 0;
                        if (progress != null)
                        {
                            if (total > 0)
                                progress.Report(string.Format("正在下载 LX Music 安装包… 0.0 / {0:0.0} MB", total / 1048576.0));
                            else
                                progress.Report("正在下载 LX Music 安装包…");
                        }
                        using (Stream input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (FileStream output = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 131072, true))
                        {
                            byte[] buffer = new byte[131072];
                            while (true)
                            {
                                int read = await input.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                                if (read <= 0) break;
                                await output.WriteAsync(buffer, 0, read).ConfigureAwait(false);
                                received += read;
                                if (progress != null && (received - lastReported >= 1048576L || (total > 0 && received >= total)))
                                {
                                    lastReported = received;
                                    if (total > 0)
                                        progress.Report(string.Format("正在下载 LX Music 安装包… {0:0.0} / {1:0.0} MB", received / 1048576.0, total / 1048576.0));
                                    else
                                        progress.Report(string.Format("正在下载 LX Music 安装包… {0:0.0} MB", received / 1048576.0));
                                }
                            }
                        }
                    }
                    }
                }
                if (!IsValidLxMusicInstaller(partPath))
                    throw new Exception("下载的 LX Music 安装包无效（文件过小或格式不正确）");
                if (File.Exists(destinationPath)) File.Delete(destinationPath);
                File.Move(partPath, destinationPath);
            }
            catch
            {
                try { if (File.Exists(partPath)) File.Delete(partPath); } catch { }
                throw;
            }
        }

        public static async Task<string> EnsureLxMusicInstalledAsync(IProgress<string> progress)
        {
            string installer = null;
            Exception onlineError = null;
            try
            {
                if (progress != null) progress.Report("正在查询 LX Music 最新安装包…");
                string url = await GetLatestLxMusicInstallerUrlAsync().ConfigureAwait(false);
                string fileName = Path.GetFileName(new Uri(url).LocalPath);
                string cachedExact = Path.Combine(LxMusicUpdaterPendingDir(), fileName);
                if (IsValidLxMusicInstaller(cachedExact))
                {
                    installer = cachedExact;
                    if (progress != null) progress.Report("发现本机已有最新版安装包：" + fileName);
                }
                else
                {
                    string tempDir = Path.Combine(Path.GetTempPath(), "LxSourceDesk");
                    string destination = Path.Combine(tempDir, fileName);
                    if (progress != null) progress.Report("正在下载官方最新版：" + fileName);
                    await DownloadLxMusicInstallerAsync(url, destination, progress).ConfigureAwait(false);
                    installer = destination;
                }
            }
            catch (Exception error)
            {
                onlineError = error;
            }

            if (installer == null)
            {
                installer = FindCachedLxMusicInstaller();
                if (installer != null && progress != null)
                    progress.Report("在线获取失败，改用本机已有的 LX Music 安装包缓存。");
            }
            if (installer == null)
                throw new Exception("无法获取 LX Music 安装包：" + (onlineError == null ? "未知错误" : onlineError.Message));

            if (progress != null) progress.Report("正在静默安装 LX Music，请稍候…");
            return await InstallLxMusicAsync(installer).ConfigureAwait(false);
        }

        public static async Task<string> InstallLxMusicAsync(string installerPath)
        {
            if (!IsValidLxMusicInstaller(installerPath)) throw new Exception("LX Music 安装包无效：" + installerPath);
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = installerPath;
            startInfo.Arguments = "/S";
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            int exitCode;
            using (Process process = Process.Start(startInfo))
            {
                if (process == null) throw new Exception("无法启动 LX Music 安装程序");
                await Task.Run(delegate { process.WaitForExit(); }).ConfigureAwait(false);
                exitCode = process.ExitCode;
            }
            if (exitCode != 0) throw new Exception("LX Music 安装程序返回错误码 " + exitCode);
            for (int i = 0; i < 40; i++)
            {
                string exe = FindLxMusicExe();
                if (!string.IsNullOrEmpty(exe)) return exe;
                await Task.Delay(500).ConfigureAwait(false);
            }
            throw new Exception("安装程序已结束，但仍未找到 lx-music-desktop.exe。请检查安装是否被系统安全软件拦截。");
        }

        public static async Task CloseLxMusicAsync(IProgress<string> progress)
        {
            if (!IsLxMusicRunning()) return;
            if (progress != null) progress.Report("正在自动关闭正在运行的 LX Music…");
            bool askedToClose = false;
            Process[] processes = Process.GetProcessesByName("lx-music-desktop");
            foreach (Process process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero && process.CloseMainWindow()) askedToClose = true;
                }
                catch { }
                finally { try { process.Dispose(); } catch { } }
            }
            if (askedToClose)
            {
                for (int i = 0; i < 30 && IsLxMusicRunning(); i++) await Task.Delay(200).ConfigureAwait(false);
            }
            if (IsLxMusicRunning())
            {
                Process[] remaining = Process.GetProcessesByName("lx-music-desktop");
                foreach (Process process in remaining)
                {
                    try { process.Kill(); } catch { }
                    finally { try { process.Dispose(); } catch { } }
                }
            }
            for (int i = 0; i < 40 && IsLxMusicRunning(); i++) await Task.Delay(200).ConfigureAwait(false);
            if (IsLxMusicRunning()) throw new Exception("无法自动关闭 LX Music，请手动退出后重试");
            if (progress != null) progress.Report("LX Music 已自动关闭。");
        }

        public static async Task InitializeLxMusicDataAsync(string exe, string dataDir, IProgress<string> progress)
        {
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) throw new Exception("找不到 lx-music-desktop.exe，无法初始化数据目录");
            if (progress != null) progress.Report("正在首次启动 LX Music 以初始化数据目录…");
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = exe;
            info.UseShellExecute = true;
            info.WorkingDirectory = Path.GetDirectoryName(exe);
            Process.Start(info);
            DateTime deadline = DateTime.UtcNow.AddSeconds(35);
            while (!Directory.Exists(dataDir) && DateTime.UtcNow < deadline)
                await Task.Delay(250).ConfigureAwait(false);
            // 留出一点时间让首次启动写完默认设置，然后自动退出。
            await Task.Delay(1800).ConfigureAwait(false);
            await CloseLxMusicAsync(progress).ConfigureAwait(false);
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
            if (progress != null) progress.Report("LX Music 已自动关闭，数据目录已就绪。");
        }
    }
}
