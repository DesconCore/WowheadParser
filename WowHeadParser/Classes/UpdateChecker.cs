using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace WowHeadParser
{
    // Checks the latest GitHub Release of this fork and, when it is
    // newer than the running program, offers to open the download
    // page. Every failure (offline, no release yet, GitHub down) is
    // silent: an update check must never get in the way of parsing.
    public static class UpdateChecker
    {
        private const String LatestReleaseApiUrl =
            "https://api.github.com/repos/DesconCore/WowheadParser/releases/latest";
        private const String ReleasesPageUrl =
            "https://github.com/DesconCore/WowheadParser/releases";

        public class UpdateInfo
        {
            public Version LatestVersion;
            public String DownloadUrl;
        }

        public static Version CurrentVersion
        {
            get
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                AssemblyInformationalVersionAttribute info =
                    (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                        assembly, typeof(AssemblyInformationalVersionAttribute));
                Version version;
                if (info != null && TryParseVersion(info.InformationalVersion, out version))
                    return version;
                return assembly.GetName().Version;
            }
        }

        // "v1.2.0", "1.2.0" and "1.2.0.0" all parse; anything else
        // (a tag with a name in it, for example) does not.
        public static bool TryParseVersion(String text, out Version version)
        {
            version = null;
            if (String.IsNullOrWhiteSpace(text))
                return false;
            text = text.Trim();
            if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(1);
            // Drop any prerelease/build suffix: 1.2.0-beta -> 1.2.0
            int suffix = text.IndexOfAny(new char[] { '-', '+' });
            if (suffix >= 0)
                text = text.Substring(0, suffix);
            if (!Version.TryParse(text, out version))
                return false;
            // Normalize to three parts so 1.2 == 1.2.0 in comparisons
            // (Version treats a missing part as -1, not 0).
            version = new Version(version.Major, version.Minor,
                Math.Max(version.Build, 0));
            return true;
        }

        public static async Task<UpdateInfo> CheckForUpdateAsync()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 |
                    SecurityProtocolType.Tls;
                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(
                        "WowheadParser/" + CurrentVersion);
                    client.DefaultRequestHeaders.Accept.ParseAdd(
                        "application/vnd.github+json");

                    using (HttpResponseMessage response =
                        await client.GetAsync(LatestReleaseApiUrl)
                            .ConfigureAwait(false))
                    {
                        // 404 simply means no release was published yet.
                        if (!response.IsSuccessStatusCode)
                            return null;
                        String json = await response.Content
                            .ReadAsStringAsync().ConfigureAwait(false);
                        JObject release = JObject.Parse(json);

                        Version latest;
                        if (!TryParseVersion((String)release["tag_name"], out latest))
                            return null;
                        if (latest <= CurrentVersion)
                            return null;

                        String downloadUrl = (String)release["html_url"];
                        JArray assets = release["assets"] as JArray;
                        if (assets != null)
                        {
                            foreach (JObject asset in assets)
                            {
                                String name = (String)asset["name"];
                                String url = (String)asset["browser_download_url"];
                                if (!String.IsNullOrEmpty(url) &&
                                    !String.IsNullOrEmpty(name) &&
                                    name.EndsWith(".zip",
                                        StringComparison.OrdinalIgnoreCase))
                                {
                                    downloadUrl = url;
                                    break;
                                }
                            }
                        }
                        if (String.IsNullOrEmpty(downloadUrl))
                            downloadUrl = ReleasesPageUrl;

                        return new UpdateInfo
                        {
                            LatestVersion = latest,
                            DownloadUrl = downloadUrl
                        };
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static void ShowUpdatePrompt(UpdateInfo update)
        {
            if (update == null)
                return;
            DialogResult answer = MessageBox.Show(
                "A new version of WowheadParser is available: v" +
                update.LatestVersion + "\r\n" +
                "You are running v" + CurrentVersion + ".\r\n\r\n" +
                "Open the download page now?",
                "WowheadParser update",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (answer != DialogResult.Yes)
                return;
            try
            {
                Process.Start(new ProcessStartInfo(update.DownloadUrl)
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // No browser could be opened; nothing else to do.
            }
        }
    }
}
