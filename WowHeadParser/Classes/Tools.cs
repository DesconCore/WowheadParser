/*
 * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json.Linq;
using Microsoft.Win32;

namespace WowHeadParser
{
    public struct ItemExtendedCostEntry
    {
        public UInt32 ID;
        public List<UInt32> RequiredItem;               // required item id
        public List<UInt32> RequiredCurrencyCount;      // required curency count
        public List<UInt16> RequiredItemCount;          // required count of 1st item
        public UInt16 RequiredPersonalArenaRating;      // required personal arena rating
        public List<UInt16> RequiredCurrency;           // required curency id
        public Byte RequiredArenaSlot;                  // arena slot restrictions (min slot value)
        public Byte RequiredFactionId;
        public Byte RequiredFactionStanding;
        public Byte RequirementFlags;
        public Byte RequiredAchievement;
    };

    public struct PlayerConditionEntry
    {
        public Int32 ID;                                                      // 0
        public Int32 Flags;                                                   // 1
        public Int32 MinLevel;                                                // 2
        public Int32 MaxLevel;                                                // 3
        public Int32 RaceMask;                                                // 4
        public Int32 ClassMask;                                               // 5
        public Int32 Gender;                                                  // 6
        public Int32 NativeGender;                                            // 7
        public List<Int32> SkillID;                                           // 8-11
        public List<Int32> MinSkill;                                          // 12-15
        public List<Int32> MaxSkill;                                          // 16-19
        public Int32 SkillLogic;                                              // 20
        public Int32 LanguageID;                                              // 21
        public Int32 MinLanguage;                                             // 22
        public Int32 MaxLanguage;                                             // 23
        public List<Int32> MinFactionID;                                      // 24-26
        public Int32 MaxFactionID;                                            // 27
        public List<Int32> MinReputation;                                     // 28-30
        public Int32 MaxReputation;                                           // 31
        public Int32 ReputationLogic;                                         // 32
        public Int32 MinPVPRank;                                              // 33
        public Int32 MaxPVPRank;                                              // 34
        public Int32 PvpMedal;                                                // 35
        public Int32 PrevQuestLogic;                                          // 36
        public List<Int32> PrevQuestID;                                       // 37-40
        public Int32 CurrQuestLogic;                                          // 41
        public List<Int32> CurrQuestID;                                       // 42-45
        public Int32 CurrentCompletedQuestLogic;                              // 46
        public List<Int32> CurrentCompletedQuestID;                           // 47-50
        public Int32 SpellLogic;                                              // 51
        public List<Int32> SpellID;                                           // 52-55
        public Int32 ItemLogic;                                               // 56
        public List<Int32> ItemID;                                            // 57-60
        public List<Int32> ItemCount;                                         // 61-64
        public Int32 ItemFlags;                                               // 65
        public List<Int32> Explored;                                          // 66-67
        public List<Int32> Time;                                              // 68-69
        public Int32 AuraSpellLogic;                                          // 70
        public List<Int32> AuraSpellID;                                       // 71-74
        public Int32 WorldStateExpressionID;                                  // 75
        public Int32 WeatherID;                                               // 76
        public Int32 PartyStatus;                                             // 77
        public Int32 LifetimeMaxPVPRank;                                      // 78
        public Int32 AchievementLogic;                                        // 79
        public List<Int32> Achievement;                                       // 80-83
        public Int32 LfgLogic;                                                // 84
        public List<Int32> LfgStatus;                                         // 85-88
        public List<Int32> LfgCompare;                                        // 89-92
        public List<Int32> LfgValue;                                          // 93-96
        public Int32 AreaLogic;                                               // 97
        public List<Int32> AreaID;                                            // 98-101
        public Int32 CurrencyLogic;                                           // 102
        public List<Int32> CurrencyID;                                        // 103-106
        public List<Int32> CurrencyCount;                                     // 107-110
        public Int32 QuestKillID;                                             // 111
        public Int32 QuestKillLogic;                                          // 112
        public List<Int32> QuestKillMonster;                                  // 113-116
        public Int32 MinExpansionLevel;                                       // 117
        public Int32 MaxExpansionLevel;                                       // 118
        public Int32 MinExpansionTier;                                        // 119
        public Int32 MaxExpansionTier;                                        // 120
        public Int32 MinGuildLevel;                                           // 121
        public Int32 MaxGuildLevel;                                           // 122
        public Int32 PhaseUseFlags;                                           // 123
        public Int32 PhaseID;                                                 // 124
        public Int32 PhaseGroupID;                                            // 125
        public Int32 MinAvgItemLevel;                                         // 126
        public Int32 MaxAvgItemLevel;                                         // 127
        public Int32 MinAvgEquippedItemLevel;                                 // 128
        public Int32 MaxAvgEquippedItemLevel;                                 // 129
        public Int32 ChrSpecializationIndex;                                  // 130
        public Int32 ChrSpecializationRole;                                   // 131
        public String FailureDescriptionLang;                                 // 132
        public Int32 PowerType;                                               // 133
        public Int32 PowerTypeComp;                                           // 134
        public Int32 PowerTypeValue;                                          // 135
    };

    enum CurrencyFlags
    {
        CURRENCY_FLAG_TRADEABLE             = 0x01,
        CURRENCY_FLAG_HIGH_PRECISION        = 0x08,
        CURRENCY_FLAG_ARCHAEOLOGY_FRAGMENT  = 0x20,
        CURRENCY_FLAG_HAS_SEASON_COUNT      = 0x80
    };

    struct CurrencyTypesEntry
    {
        public UInt32 ID;
        public String Name;
        public UInt32 MaxQty;
        public UInt32 MaxEarnablePerWeek;
        public String Description;
        public Byte CategoryID;
        public Byte SpellCategory;
        public Byte Quality;
        public UInt32 InventoryIconFileDataID;
        public UInt32 SpellWeight;
        public UInt32 FactionID;
        public Byte ItemGroupSoundsID;
        public Byte XpQuestDifficulty;
        public UInt32 AwardConditionID;
        public UInt32 MaxQtyWorldStateID;
        public UInt32 Flags0;
        public UInt32 Flags1;

        public bool HasPrecision()   { return (Flags0 & (int)CurrencyFlags.CURRENCY_FLAG_HIGH_PRECISION) != 0; }
        public bool HasSeasonCount() { return (Flags0 & (int)CurrencyFlags.CURRENCY_FLAG_HAS_SEASON_COUNT) != 0; }
        public float GetPrecision()  { return HasPrecision() ? 100.0f : 1.0f; }
    };

    public enum UnitClass
    {
        UNIT_CLASS_WARRIOR  = 1,
        UNIT_CLASS_PALADIN  = 2,
        UNIT_CLASS_ROGUE    = 4,
        UNIT_CLASS_MAGE     = 8
    };

    class Tools
    {
        [ThreadStatic] public static int LastFetchStatus;
        [ThreadStatic] public static String LastFetchError;
        [ThreadStatic] public static bool LastFetchWasChallenge;
        // Why the headless-browser full page failed, for the .sql
        // comment: never leave the user guessing again.
        [ThreadStatic] public static String LastFullPageDiagnostic;

        private static HttpClient SharedHttpClient;
        private static CookieContainer SharedCookies;
        private static readonly object HttpClientLock = new object();
        private static readonly object FetchLock = new object();
        private static readonly object SessionLock = new object();
        private static DateTime LastRequestUtc = DateTime.MinValue;
        private static bool SessionWarmedUp;
        // Speed: once the WAF has challenged the direct fetch and
        // the patient retry chain still failed, every following
        // entity in a range used to repeat the whole chain
        // (direct hit + 3s sleep + session re-warm + retry + 8s
        // sleep + re-warm + retry) before the headless browser
        // that actually works - ~8s of pure waiting per ID.
        // Remember the block for a while and go straight to the
        // headless browser; the direct path is retried after the
        // window expires.
        private static DateTime DirectFetchBlockedUntilUtc = DateTime.MinValue;
        private static readonly object DirectBlockedLock = new object();

        // One shared client with cookies + compression and full
        // browser headers. Wowhead sits behind an anti-bot WAF:
        // a bare HttpClient with only a User-Agent gets a 403
        // challenge page (no entity data at all), which used to
        // surface as "unexpected Wowhead page format" even for
        // valid pages such as item=49623 (Shadowmourne).
        public static HttpClient InitHttpClient()
        {
            lock (HttpClientLock)
            {
                if (SharedHttpClient != null)
                    return SharedHttpClient;

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

                // Measured Wowhead/AWS WAF behaviour: browser-shaped
                // headers but NO cookie at all -> HTTP 202 carrying
                // window.gokuProps (the silent JavaScript challenge,
                // which HttpClient cannot run); headers plus any
                // cookie -> HTTP 200 with the real page. So never
                // send the first request cookieless: seed a harmless
                // first-party preference cookie. Real cookies the
                // site sets (including aws-waf-token) are stored in
                // the same container and sent from then on.
                SharedCookies = new CookieContainer();
                try
                {
                    SharedCookies.Add(new Uri("https://www.wowhead.com/"),
                        new Cookie("comments_sort", "0", "/", ".wowhead.com"));
                }
                catch (Exception) { }

                HttpClientHandler handler = new HttpClientHandler();
                handler.CookieContainer = SharedCookies;
                handler.UseCookies = true;
                handler.AllowAutoRedirect = true;
                handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

                HttpClient httpClient = new HttpClient(handler);
                httpClient.Timeout = TimeSpan.FromSeconds(30);
                // Only headers that are true for every request go
                // here. Accept / Referer / Sec-Fetch-* differ between
                // a page navigation and the tooltip JSON API, and
                // sending document/navigate headers to the JSON host
                // (or same-origin with no real navigation) is exactly
                // the kind of mismatch the WAF challenges with 202.
                // FetchWowheadOnce sets those per request.
                httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                httpClient.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");
                httpClient.DefaultRequestHeaders.Add("sec-ch-ua", "\"Google Chrome\";v=\"131\", \"Chromium\";v=\"131\", \"Not_A Brand\";v=\"24\"");
                httpClient.DefaultRequestHeaders.Add("sec-ch-ua-mobile", "?0");
                httpClient.DefaultRequestHeaders.Add("sec-ch-ua-platform", "\"Windows\"");
                SharedHttpClient = httpClient;
                return SharedHttpClient;
            }
        }

        private static bool ValidateRemoteCertificate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors error)
        {
            // If the certificate is a valid, signed certificate, return true.
            if (error == System.Net.Security.SslPolicyErrors.None)
            {
                return true;
            }

            Console.WriteLine("X509Certificate [{0}] Policy Error: '{1}'",
                cert.Subject,
                error.ToString());

            return false;
        }

        // Visit the WotLK front page once per process (or again
        // after a 202, when the WAF token may have expired: its
        // immunity time is 300s by default) so the shared cookie
        // container holds whatever the site sets, instead of the
        // first entity request arriving as a stranger.
        private static void EnsureWowheadSession(HttpClient webClient, bool force)
        {
            lock (SessionLock)
            {
                if (SessionWarmedUp && !force)
                    return;
                FetchWowheadOnce("https://www.wowhead.com/wotlk", webClient, false);
                // Only count the session as warmed when the front
                // page really came through; a 202 challenge here
                // means the next entity request would be challenged
                // too (and loot/listviews only exist on the full
                // page), so let the next parse warm up again.
                SessionWarmedUp = !LastFetchWasChallenge && LastFetchStatus < 400;
            }
        }

        private static String FetchWowheadOnce(String url, HttpClient webClient)
        {
            return FetchWowheadOnce(url, webClient, true);
        }

        private static String FetchWowheadOnce(String url, HttpClient webClient, bool allowRetry)
        {
            if (webClient == null)
                webClient = InitHttpClient();

            // Serialize every Wowhead request and keep at least
            // 1.5s between them. Range mode runs 4 workers and the
            // fallbacks used to fire up to 8 rapid hits per entity
            // (page + dataEnv + tooltip + xml, each retried), which
            // is what trips the WAF rate rules in the first place.
            lock (FetchLock)
            {
                int maxAttempts = allowRetry ? 3 : 1;
                for (int attempt = 0; attempt < maxAttempts; ++attempt)
                {
                    TimeSpan sinceLast = DateTime.UtcNow - LastRequestUtc;
                    if (sinceLast.TotalMilliseconds < 1500)
                        Thread.Sleep(1500 - (int)sinceLast.TotalMilliseconds);

                    LastFetchStatus = 0;
                    LastFetchError = "";
                    LastFetchWasChallenge = false;
                    try
                    {
                        bool isTooltip = url.IndexOf("nether.wowhead.com", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isXml = url.IndexOf("?xml", StringComparison.OrdinalIgnoreCase) >= 0
                            || url.IndexOf("&xml", StringComparison.OrdinalIgnoreCase) >= 0;
                        using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
                        {
                            if (isTooltip)
                            {
                                request.Headers.TryAddWithoutValidation("Accept", "application/json, text/javascript, */*; q=0.01");
                                request.Headers.TryAddWithoutValidation("Referer", "https://www.wowhead.com/wotlk");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "empty");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "cors");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Site", "same-site");
                            }
                            else if (isXml)
                            {
                                request.Headers.TryAddWithoutValidation("Accept", "application/xml, text/xml, */*; q=0.01");
                                request.Headers.TryAddWithoutValidation("Referer", "https://www.wowhead.com/wotlk");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "empty");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "cors");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Site", "same-origin");
                            }
                            else
                            {
                                // A typed/bookmarked navigation: no
                                // Referer, Sec-Fetch-Site: none.
                                request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
                                request.Headers.TryAddWithoutValidation("Upgrade-Insecure-Requests", "1");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-Site", "none");
                                request.Headers.TryAddWithoutValidation("Sec-Fetch-User", "?1");
                            }

                            LastRequestUtc = DateTime.UtcNow;
                            using (HttpResponseMessage response = webClient.SendAsync(request).Result)
                            {
                                LastFetchStatus = (int)response.StatusCode;
                                using (HttpContent content = response.Content)
                                {
                                    String html = content.ReadAsStringAsync().Result ?? "";
                                    LastFetchWasChallenge = IsChallengePage(html);
                                    IEnumerable<String> wafAction;
                                    if (response.Headers.TryGetValues("x-amzn-waf-action", out wafAction))
                                        LastFetchWasChallenge = true;
                                    // 202 is a *success* status carrying
                                    // the silent JS challenge and 405 is
                                    // the CAPTCHA variant; neither is
                                    // entity data, whatever the body says.
                                    if (LastFetchStatus == 202 || LastFetchStatus == 405)
                                        LastFetchWasChallenge = true;
                                    if (!response.IsSuccessStatusCode || LastFetchWasChallenge)
                                        LastFetchError = "HTTP " + LastFetchStatus + " " + response.ReasonPhrase;

                                    bool rateLimited = LastFetchStatus == 429 || LastFetchStatus == 503;
                                    bool blocked = LastFetchWasChallenge
                                        || LastFetchStatus == 403 || rateLimited;
                                    if (blocked && attempt + 1 < maxAttempts)
                                    {
                                        // Challenge/403: one retry, the
                                        // response may have set a cookie
                                        // that lets the next hit through.
                                        // Rate limit: back off longer.
                                        if (!rateLimited && attempt >= 1)
                                            return html;
                                        Thread.Sleep(rateLimited ? (attempt == 0 ? 5000 : 10000) : 3000);
                                        continue;
                                    }
                                    return html;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LastFetchError = ex.GetBaseException().Message;
                        Console.Write(ex);
                        return "";
                    }
                }
                return "";
            }
        }


        // Other Wowhead formats, tried in order when the normal
        // page is blocked or comes back in an unexpected format:
        //   1. the same page with ?dataEnv=6 (Wrath data
        //      environment) - still a full page, listviews kept;
        //   2. the tooltip JSON API on nether.wowhead.com
        //      (/wotlk/tooltip/<type>/<id>) - name/quality/icon/
        //      tooltip only, no listviews;
        //   3. the legacy &xml format (<type>=<id>&xml) - same
        //      fields as the tooltip, in XML.
        // Formats 2 and 3 are converted into a small page in the
        // shape the extractors already understand
        // (WH.Gatherer.addData), so entity name/locale parsing
        // works even when the full page cannot be read. Loot /
        // vendor / quest listviews only exist on the full page:
        // with a tooltip fallback those options simply generate
        // no SQL instead of failing as "unexpected format".
        public static String GetHtmlFromWowhead(String url, HttpClient webClient = null)
        {
            if (webClient == null)
                webClient = InitHttpClient();

            String type;
            int id;
            bool isEntity = TryParseEntityUrl(url, out type, out id);
            LastFullPageDiagnostic = "";

            // A full page saved next to the exe (pages\npc-3.html)
            // always wins: the browser passes the anti-bot check
            // that HttpClient cannot, and loot/vendor/quest
            // listviews only exist on the full page. Pages fetched
            // successfully below are cached in the same folder, so
            // a repeat parse never has to fight the WAF again.
            // Delete the file to force a fresh download.
            if (isEntity)
            {
                String localPage = TryLoadLocalPage(type, id);
                if (localPage != null)
                {
                    LastFetchStatus = 200;
                    LastFetchWasChallenge = false;
                    LastFetchError = "";
                    return localPage;
                }
            }

            bool directKnownBlocked;
            lock (DirectBlockedLock)
                directKnownBlocked = DateTime.UtcNow < DirectFetchBlockedUntilUtc;
            String html = "";
            if (directKnownBlocked)
            {
                LastFetchStatus = 202;
                LastFetchWasChallenge = true;
                LastFetchError = "HTTP 202 (direct fetch recently challenged; headless browser used)";
            }
            if (!directKnownBlocked)
            {
            EnsureWowheadSession(webClient, false);
            html = FetchWowheadOnce(url, webClient);
            if (!isEntity)
                return html;
            if (IsUsableEntityPage(html, type, id))
            {
                SaveLocalPage(type, id, html);
                return html;
            }
            if (IsFetchBlocked(html))
            {
                // 202/403 on the page itself: the WAF token may be
                // missing or expired. Re-visit the front page to
                // refresh cookies, then try the entity once more.
                EnsureWowheadSession(webClient, true);
                String retryHtml = FetchWowheadOnce(url, webClient, false);
                if (IsUsableEntityPage(retryHtml, type, id))
                {
                    SaveLocalPage(type, id, retryHtml);
                    return retryHtml;
                }
                if (IsFetchBlocked(retryHtml))
                {
                    html = retryHtml;
                    // Loot/vendor/quest listviews only exist on the
                    // full page; the tooltip fallback below has no
                    // drops at all. One patient retry after a pause
                    // (WAF immunity is short) is worth it before
                    // giving up on the full page.
                    Thread.Sleep(8000);
                    EnsureWowheadSession(webClient, true);
                    retryHtml = FetchWowheadOnce(url, webClient, false);
                    if (IsUsableEntityPage(retryHtml, type, id))
                    {
                        SaveLocalPage(type, id, retryHtml);
                        return retryHtml;
                    }
                    if (IsFetchBlocked(retryHtml))
                        html = retryHtml;
                }
            }
            if (IsFetchBlocked(html))
            {
                // The whole direct chain failed against the WAF:
                // do not repeat it for every ID in the range.
                lock (DirectBlockedLock)
                    DirectFetchBlockedUntilUtc = DateTime.UtcNow.AddSeconds(300);
            }
            }
            // A real 404 means the entity does not exist; the
            // other formats would only repeat that. A not-found
            // page can still arrive behind a 202 challenge
            // status (range gaps such as npc 9-12 do not exist
            // on Wowhead): report it as not found, never as
            // anti-bot, or every gap in a range looks blocked.
            if (LastFetchStatus == 404 || IsNotFoundPage(html))
            {
                LastFetchStatus = 404;
                LastFetchWasChallenge = false;
                LastFetchError = "";
                return html;
            }

            int primaryStatus = LastFetchStatus;
            bool primaryChallenge = LastFetchWasChallenge;
            String primaryError = LastFetchError;

            // When www.wowhead.com itself is challenging us (202),
            // the dataEnv and &xml formats live on the same host
            // behind the same WAF: asking again only adds rapid
            // hits and makes the block worse. Go straight to the
            // tooltip host in that case.
            bool hostBlocked = directKnownBlocked || IsFetchBlocked(html);

            // Format 1: full page, Wrath data environment.
            if (!hostBlocked)
            {
                String dataEnvUrl = url + (url.IndexOf('?') >= 0 ? "&" : "?") + "dataEnv=6";
                String dataEnvHtml = FetchWowheadOnce(dataEnvUrl, webClient);
                if (IsUsableEntityPage(dataEnvHtml, type, id))
                {
                    SaveLocalPage(type, id, dataEnvHtml);
                    return dataEnvHtml;
                }
            }

            // Existence check before the headless browser: IDs
            // that do not exist on Wowhead (range gaps such as
            // npc 9-12) used to burn a headless load plus the
            // anti-bot cooldowns and then be reported as
            // "blocked (HTTP 202)", because the primary fetch
            // status was restored at the end. The tooltip host
            // is separate from the challenged www host and
            // answers definitively: a name means it exists, an
            // error/404 means it does not. Only a definitive
            // not-found stops here; a challenged or empty
            // tooltip answer is inconclusive and the headless
            // full page below still gets its chance. Zones are
            // skipped: their tooltip record is not a reliable
            // existence oracle.
            String tooltipSynthesized = null;
            bool tooltipChecked = false;
            if (type != "zone")
            {
                String tooltipUrlEarly = "https://nether.wowhead.com/wotlk/tooltip/" + type + "/" + id + "?locale=0";
                String tooltipJsonEarly = FetchWowheadOnce(tooltipUrlEarly, webClient);
                int tooltipStatus = LastFetchStatus;
                bool tooltipChallenge = LastFetchWasChallenge;
                tooltipChecked = true;
                tooltipSynthesized = SynthesizePageFromTooltipJson(tooltipJsonEarly, type, id);
                if (tooltipSynthesized == null && !tooltipChallenge
                    && IsTooltipNotFound(tooltipJsonEarly, tooltipStatus))
                {
                    LastFetchStatus = 404;
                    LastFetchWasChallenge = false;
                    LastFetchError = "";
                    return "";
                }
                // Restore the primary failure for the report
                // below; the tooltip probe must not rewrite it.
                LastFetchStatus = primaryStatus;
                LastFetchWasChallenge = primaryChallenge;
                LastFetchError = primaryError;
            }

            // Format 1b: the full page through headless Microsoft
            // Edge. The 202 answer is a silent JavaScript challenge
            // HttpClient can never run, but Edge is a real browser
            // and already installed on Windows 10/11, so it passes
            // the check and returns the real page - listviews and
            // loot included. Only tried when the direct fetch
            // failed, before giving up to the tooltip format.
            String edgeHtml = TryFetchFullPageWithEdge(url);
            if (IsUsableEntityPageContent(edgeHtml, type, id))
            {
                SaveLocalPage(type, id, edgeHtml);
                LastFetchStatus = 200;
                LastFetchWasChallenge = false;
                LastFetchError = "";
                return edgeHtml;
            }
            // The headless browser got Wowhead's own not-found
            // page: the ID does not exist. Report 404, not the
            // blocked primary fetch.
            if (IsNotFoundPage(edgeHtml))
            {
                LastFetchStatus = 404;
                LastFetchWasChallenge = false;
                LastFetchError = "";
                return edgeHtml;
            }

            // Format 2: tooltip JSON API (different host).
            // Reuse the existence-check answer when there is
            // one instead of asking the tooltip host twice.
            String synthesized = tooltipSynthesized;
            if (!tooltipChecked)
            {
                String tooltipUrl = "https://nether.wowhead.com/wotlk/tooltip/" + type + "/" + id + "?locale=0";
                String tooltipJson = FetchWowheadOnce(tooltipUrl, webClient);
                synthesized = SynthesizePageFromTooltipJson(tooltipJson, type, id);
            }
            if (synthesized != null)
            {
                LastFetchStatus = 200;
                LastFetchWasChallenge = false;
                LastFetchError = "";
                return synthesized;
            }

            // Format 3: legacy XML (same host, skip when blocked).
            String xml = hostBlocked ? "" :
                FetchWowheadOnce(url + (url.IndexOf('?') >= 0 ? "&" : "?") + "xml", webClient);
            synthesized = SynthesizePageFromXml(xml, type, id);
            if (synthesized != null)
            {
                LastFetchStatus = 200;
                LastFetchWasChallenge = false;
                LastFetchError = "";
                return synthesized;
            }

            // Nothing worked: report the original page failure,
            // not the last fallback's.
            LastFetchStatus = primaryStatus;
            LastFetchWasChallenge = primaryChallenge;
            LastFetchError = primaryError;
            return html;
        }


        // Headless anti-bot pacing: ONE browser at a time.
        // Three parallel headless browsers (each with a fresh
        // profile slot, so no WAF token) hammering Wowhead at
        // once is exactly what trips the anti-bot: a Creature
        // range came back with ID after ID blocked (HTTP 202).
        // Serialized loads with a minimum gap, one shared
        // profile that keeps its token, warm-up once, and a
        // shared cooldown after a challenge are slower per page
        // but the pages actually arrive.
        private const int HeadlessSlots = 1;
        private const int HeadlessMinGapMs = 2500;
        private static DateTime LastHeadlessLoadUtc = DateTime.MinValue;
        private static DateTime HeadlessCooldownUntilUtc = DateTime.MinValue;
        private static readonly object HeadlessPaceLock = new object();

        // Wait out a shared anti-bot cooldown (set when a
        // headless load got the challenge page) plus the
        // minimum gap between headless loads. Called with the
        // single slot held, so a range pauses as a whole
        // instead of burning every remaining ID as "blocked"
        // in a few seconds.
        private static void WaitHeadlessPacing()
        {
            while (true)
            {
                int waitMs;
                lock (HeadlessPaceLock)
                {
                    DateTime now = DateTime.UtcNow;
                    DateTime earliest = LastHeadlessLoadUtc.AddMilliseconds(HeadlessMinGapMs);
                    if (HeadlessCooldownUntilUtc > earliest)
                        earliest = HeadlessCooldownUntilUtc;
                    waitMs = (int)(earliest - now).TotalMilliseconds;
                    if (waitMs <= 0)
                    {
                        LastHeadlessLoadUtc = now;
                        return;
                    }
                }
                Thread.Sleep(Math.Min(waitMs, 1000));
            }
        }

        private static void StartHeadlessCooldown(int seconds)
        {
            lock (HeadlessPaceLock)
            {
                DateTime until = DateTime.UtcNow.AddSeconds(seconds);
                if (until > HeadlessCooldownUntilUtc)
                    HeadlessCooldownUntilUtc = until;
            }
        }
        private static readonly object EdgeSlotLock = new object();
        private static readonly bool[] EdgeSlotBusy = new bool[HeadlessSlots];
        private static readonly HashSet<String> WarmedProfiles = new HashSet<String>();
        private static List<String> CachedBrowsers;
        private static String WorkingBrowser;

        private static int AcquireEdgeSlot()
        {
            lock (EdgeSlotLock)
            {
                while (true)
                {
                    for (int i = 0; i < HeadlessSlots; ++i)
                        if (!EdgeSlotBusy[i])
                        {
                            EdgeSlotBusy[i] = true;
                            return i;
                        }
                    Monitor.Wait(EdgeSlotLock);
                }
            }
        }

        private static void ReleaseEdgeSlot(int slot)
        {
            lock (EdgeSlotLock)
            {
                EdgeSlotBusy[slot] = false;
                Monitor.PulseAll(EdgeSlotLock);
            }
        }

        private static String PagesDirectory()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pages");
        }

        // pages\npc-3.html (also accepts npc=3.html / npc3.html,
        // the names a browser "Save page as" tends to produce).
        private static String TryLoadLocalPage(String type, int id)
        {
            try
            {
                String[] names =
                {
                    type + "-" + id + ".html",
                    type + "=" + id + ".html",
                    type + id + ".html",
                };
                foreach (String name in names)
                {
                    String path = Path.Combine(PagesDirectory(), name);
                    if (!File.Exists(path))
                        continue;
                    String html = File.ReadAllText(path);
                    if (IsUsableEntityPageContent(html, type, id)
                        && !IsFallbackFormatPage(html))
                        return html;
                }
            }
            catch (Exception) { }
            return null;
        }

        private static void SaveLocalPage(String type, int id, String html)
        {
            try
            {
                if (String.IsNullOrEmpty(html) || IsFallbackFormatPage(html))
                    return;
                Directory.CreateDirectory(PagesDirectory());
                File.WriteAllText(
                    Path.Combine(PagesDirectory(), type + "-" + id + ".html"),
                    html, Encoding.UTF8);
            }
            catch (Exception) { }
        }

        // Browsers that can run the anti-bot JavaScript for us.
        // The fixed install folders alone were not enough (a PC
        // with Brave reported "no browser found"), so this also
        // asks Windows itself: the App Paths registry keys every
        // browser installer writes, the default-browser ProgId
        // command, the PATH, and an optional browser.txt next to
        // the exe with a full path on its first line.
        private static void AddBrowser(List<String> found, String path)
        {
            if (String.IsNullOrEmpty(path))
                return;
            path = path.Trim().Trim('"');
            // Expand %ProgramFiles% style values from the registry.
            path = Environment.ExpandEnvironmentVariables(path);
            if (File.Exists(path) && !found.Contains(path))
                found.Add(path);
        }

        private static String ExeFromCommand(String command)
        {
            if (String.IsNullOrEmpty(command))
                return null;
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int end = command.IndexOf('"', 1);
                return end > 1 ? command.Substring(1, end - 1) : null;
            }
            int space = command.IndexOf(' ');
            return space > 0 ? command.Substring(0, space) : command;
        }

        private static List<String> FindBrowserExecutables()
        {
            List<String> found = new List<String>();

            // 1. Manual override: browser.txt next to the exe.
            try
            {
                String overrideFile = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "browser.txt");
                if (File.Exists(overrideFile))
                    foreach (String line in File.ReadAllLines(overrideFile))
                        AddBrowser(found, line);
            }
            catch (Exception) { }

            // 2. App Paths registry (HKCU then HKLM): where every
            //    browser installer registers its exe, wherever
            //    it was actually installed (any drive/folder).
            String[] exeNames =
            {
                "msedge.exe", "chrome.exe", "brave.exe",
                "vivaldi.exe", "opera.exe", "chromium.exe",
            };
            foreach (String exe in exeNames)
            {
                foreach (RegistryKey hive in
                    new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine })
                {
                    try
                    {
                        using (RegistryKey key = hive.OpenSubKey(
                            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                        {
                            if (key != null)
                                AddBrowser(found, key.GetValue(null) as String);
                        }
                    }
                    catch (Exception) { }
                }
            }

            // 3. The user's default browser, whatever it is.
            try
            {
                String progId = null;
                using (RegistryKey choice = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice"))
                {
                    if (choice != null)
                        progId = choice.GetValue("ProgId") as String;
                }
                if (!String.IsNullOrEmpty(progId))
                {
                    foreach (RegistryKey hive in
                        new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine })
                    {
                        try
                        {
                            using (RegistryKey cmd = hive.OpenSubKey(
                                @"SOFTWARE\Classes\" + progId + @"\shell\open\command"))
                            {
                                if (cmd != null)
                                    AddBrowser(found,
                                        ExeFromCommand(cmd.GetValue(null) as String));
                            }
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception) { }

            // 4. Fixed install folders (per-machine and per-user).
            String[][] candidates =
            {
                new String[] { "Microsoft", "Edge", "Application", "msedge.exe" },
                new String[] { "Microsoft", "Edge Beta", "Application", "msedge.exe" },
                new String[] { "Google", "Chrome", "Application", "chrome.exe" },
                new String[] { "BraveSoftware", "Brave-Browser", "Application", "brave.exe" },
                new String[] { "BraveSoftware", "Brave-Browser-Beta", "Application", "brave.exe" },
                new String[] { "Vivaldi", "Application", "vivaldi.exe" },
                new String[] { "Programs", "Opera", "opera.exe" },
                new String[] { "Chromium", "Application", "chrome.exe" },
            };
            String[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            };
            foreach (String[] parts in candidates)
                foreach (String root in roots)
                    if (!String.IsNullOrEmpty(root))
                        AddBrowser(found, Path.Combine(root, Path.Combine(parts)));

            // 5. PATH.
            try
            {
                String pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!String.IsNullOrEmpty(pathEnv))
                    foreach (String dir in pathEnv.Split(';'))
                        foreach (String exe in exeNames)
                            if (!String.IsNullOrEmpty(dir))
                                AddBrowser(found, Path.Combine(dir.Trim(), exe));
            }
            catch (Exception) { }

            return found;
        }

        // One headless dump-dom run. The profile directory is
        // PERSISTENT (pages\browser-profile next to the exe):
        // the anti-bot challenge sets a token cookie and reloads
        // the page, and a throwaway profile discarded that token
        // after every attempt, so the next run was challenged
        // from zero again. Keeping the profile lets the token
        // survive between the warm-up, the retries and future
        // parses. Delete pages\browser-profile to reset it.
        private static String RunHeadlessDumpDom(String browser,
            String profileDir, String url, out String diagnostic)
        {
            diagnostic = "";
            WaitHeadlessPacing();
            try
            {
                Directory.CreateDirectory(profileDir);
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = browser;
                // No --virtual-time-budget: it fast-forwards timers
                // and can dump the DOM before the challenge script
                // finishes its network round-trip and reload.
                // --timeout gives the real page time to settle.
                // A normal browser user-agent (no "Headless") and
                // AutomationControlled off keep the fingerprint
                // close to the user's own browser.
                startInfo.Arguments =
                    "--headless=new --disable-gpu --no-first-run "
                    + "--no-default-browser-check "
                    + "--disable-extensions --mute-audio "
                    + "--disable-blink-features=AutomationControlled "
                    + "--window-size=1280,900 "
                    + "--user-agent=\"Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
                    + "AppleWebKit/537.36 (KHTML, like Gecko) "
                    + "Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0\" "
                    + "--user-data-dir=\"" + profileDir + "\" "
                    + "--timeout=45000 "
                    + "--dump-dom \"" + url + "\"";
                startInfo.UseShellExecute = false;
                startInfo.CreateNoWindow = true;
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;
                startInfo.StandardOutputEncoding = Encoding.UTF8;

                using (Process process = Process.Start(startInfo))
                {
                    // Read asynchronously so a full pipe cannot
                    // deadlock the browser before it finishes.
                    System.Threading.Tasks.Task<String> output =
                        process.StandardOutput.ReadToEndAsync();
                    System.Threading.Tasks.Task<String> errors =
                        process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(75000))
                    {
                        try { process.Kill(); } catch (Exception) { }
                        diagnostic = Path.GetFileName(browser)
                            + " timed out after 75s";
                        return "";
                    }
                    String html = output.Result ?? "";
                    String stderr = errors.Result ?? "";
                    if (html.Length == 0)
                    {
                        diagnostic = Path.GetFileName(browser)
                            + " returned an empty page (exit "
                            + process.ExitCode + ")"
                            + (stderr.Length > 0
                                ? ": " + stderr.Trim().Split('\n')[0]
                                : "");
                    }
                    else if (IsChallengePage(html))
                    {
                        diagnostic = Path.GetFileName(browser)
                            + " still got the anti-bot challenge page ("
                            + html.Length + " chars)";
                    }
                    return html;
                }
            }
            catch (Exception ex)
            {
                diagnostic = Path.GetFileName(browser) + " failed: "
                    + ex.GetBaseException().Message;
                return "";
            }
        }

        // Fetch the full page with a headless browser. The 202
        // answer is a silent JavaScript challenge HttpClient can
        // never run, but Edge/Chrome/Brave are real browsers.
        // Sequence per browser, all in the same persistent
        // profile: warm up on the WotLK front page (the challenge
        // token cookie is set there), then the entity page, and
        // one retry of the entity page - the first entity hit may
        // itself be the challenge that sets the token, and only
        // the reload after it is the real page. Returns "" and
        // fills LastFullPageDiagnostic when everything fails; the
        // caller then falls back to the tooltip format as before.
        private static String TryFetchFullPageWithEdge(String url)
        {
            List<String> browsers;
            lock (EdgeSlotLock)
            {
                if (CachedBrowsers == null)
                    CachedBrowsers = FindBrowserExecutables();
                browsers = new List<String>(CachedBrowsers);
                if (!String.IsNullOrEmpty(WorkingBrowser)
                    && browsers.Remove(WorkingBrowser))
                    browsers.Insert(0, WorkingBrowser);
            }
            if (browsers.Count == 0)
            {
                LastFullPageDiagnostic =
                    "no Edge/Chrome/Brave browser found on this PC (checked registry App Paths, default browser, install folders and PATH; put the full browser path in browser.txt next to the exe)";
                return "";
            }

            int slot = AcquireEdgeSlot();
            try
            {
                List<String> diagnostics = new List<String>();
                foreach (String browser in browsers)
                {
                    String profileDir = Path.Combine(PagesDirectory(),
                        "browser-profile-"
                        + Path.GetFileNameWithoutExtension(browser));
                    String diagnostic;
                    bool challenged = false;

                    // Warm-up once per profile, and only count it
                    // as warmed when the front page really came
                    // through: a challenge page there means the
                    // token was just set and the page must load
                    // once more before any entity page.
                    bool warmed;
                    lock (EdgeSlotLock)
                        warmed = WarmedProfiles.Contains(profileDir);
                    if (!warmed)
                    {
                        String warmHtml = RunHeadlessDumpDom(browser,
                            profileDir, "https://www.wowhead.com/wotlk",
                            out diagnostic);
                        if (String.IsNullOrEmpty(warmHtml)
                            || IsChallengePage(warmHtml))
                            warmHtml = RunHeadlessDumpDom(browser,
                                profileDir, "https://www.wowhead.com/wotlk",
                                out diagnostic);
                        if (!String.IsNullOrEmpty(warmHtml)
                            && !IsChallengePage(warmHtml))
                        {
                            lock (EdgeSlotLock)
                                WarmedProfiles.Add(profileDir);
                        }
                    }

                    String type;
                    int id;
                    bool isEntity = TryParseEntityUrl(url, out type, out id);
                    // Up to 3 rounds for THIS entity. A challenge
                    // does not fail the ID right away and must
                    // never burn the rest of the range: start a
                    // shared cooldown (every worker waits it out
                    // in WaitHeadlessPacing), re-warm the profile
                    // so the token refreshes, then retry.
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        String html = RunHeadlessDumpDom(browser,
                            profileDir, url, out diagnostic);
                        if (!String.IsNullOrEmpty(html)
                            && !IsChallengePage(html)
                            && (!isEntity
                                || IsUsableEntityPageContent(html, type, id)))
                        {
                            LastFullPageDiagnostic = "";
                            lock (EdgeSlotLock)
                                WorkingBrowser = browser;
                            return html;
                        }
                        // Wowhead's own not-found page: the ID
                        // does not exist (range gaps such as
                        // npc 9-12). Hand it back at once - no
                        // challenge cooldown, no other browser,
                        // and the caller reports 404 instead of
                        // anti-bot for every gap in the range.
                        if (isEntity && IsNotFoundPage(html))
                        {
                            LastFullPageDiagnostic = "";
                            lock (EdgeSlotLock)
                                WorkingBrowser = browser;
                            return html;
                        }
                        challenged = IsChallengePage(html);
                        if (diagnostic.Length == 0
                            && !String.IsNullOrEmpty(html))
                            diagnostic = Path.GetFileName(browser)
                                + " returned a page (" + html.Length
                                + " chars) without the entity data";
                        if (diagnostic.Length > 0)
                            diagnostics.Add(diagnostic);
                        if (!challenged)
                            break;
                        if (attempt < 2)
                        {
                            StartHeadlessCooldown(attempt == 0 ? 20 : 45);
                            lock (EdgeSlotLock)
                                WarmedProfiles.Remove(profileDir);
                            // Pacing waits out the cooldown, then
                            // this re-warm refreshes the token.
                            RunHeadlessDumpDom(browser, profileDir,
                                "https://www.wowhead.com/wotlk",
                                out diagnostic);
                        }
                    }
                    lock (EdgeSlotLock)
                    {
                        WarmedProfiles.Remove(profileDir);
                        if (WorkingBrowser == browser)
                            WorkingBrowser = null;
                    }
                    if (challenged)
                    {
                        // Do NOT cycle through the other browsers
                        // now: each has a fresh profile without a
                        // token and only adds more challenged hits.
                        // Pause the whole range instead; the next
                        // ID probes again after the cooldown.
                        StartHeadlessCooldown(60);
                        break;
                    }
                }

                LastFullPageDiagnostic = diagnostics.Count > 0
                    ? String.Join("; ", diagnostics.ToArray())
                    : "headless browser returned no usable page";
                return "";
            }
            finally
            {
                ReleaseEdgeSlot(slot);
            }
        }

        // True when GetHtmlFromWowhead fell back to the tooltip
        // JSON / XML format: only name/quality/icon are known,
        // template fields such as level/type/family are not.
        public static bool IsFallbackFormatPage(String html)
        {
            return !String.IsNullOrEmpty(html)
                && html.IndexOf("WowheadParser fallback format:", StringComparison.Ordinal) >= 0;
        }

        private static bool TryParseEntityUrl(String url, out String type, out int id)
        {
            type = "";
            id = 0;
            if (String.IsNullOrEmpty(url))
                return false;
            Match match = Regex.Match(url, "/(item|npc|object|quest|zone|spell)=([0-9]+)");
            if (!match.Success)
                return false;
            type = match.Groups[1].Value;
            return Int32.TryParse(match.Groups[2].Value, out id);
        }

        private static bool IsUsableEntityPage(String html, String type, int id)
        {
            if (IsFetchBlocked(html))
                return false;
            return IsUsableEntityPageContent(html, type, id);
        }

        // Content-only check, for pages that did not come from
        // FetchWowheadOnce (saved local page, headless Edge):
        // LastFetchStatus still describes the blocked direct
        // fetch there and must not reject a good full page.
        private static bool IsUsableEntityPageContent(String html, String type, int id)
        {
            if (String.IsNullOrWhiteSpace(html) || IsChallengePage(html) || IsNotFoundPage(html))
                return false;
            return HasEntityLink(html, type, id)
                || html.IndexOf("g_listviews", StringComparison.Ordinal) >= 0
                || html.IndexOf("Gatherer.addData", StringComparison.Ordinal) >= 0;
        }

        // Build the minimal page shape the extractors expect from
        // a name/quality/icon/tooltip record.
        private static String SynthesizeEntityPage(String format, String type, int id,
            String name, String quality, String icon, String tooltipHtml)
        {
            if (String.IsNullOrWhiteSpace(name))
                return null;
            int gathererType = GathererTypeFor(type);
            JObject record = new JObject();
            record["id"] = id;
            record["name"] = name;
            int qualityValue;
            if (!String.IsNullOrEmpty(quality) && Int32.TryParse(quality, out qualityValue))
                record["quality"] = qualityValue;
            if (!String.IsNullOrEmpty(icon))
                record["icon"] = icon;
            JObject byId = new JObject();
            byId[id.ToString()] = record;
            return "<!-- WowheadParser fallback format: " + format + " -->\n"
                + "<a href=\"/wotlk/" + type + "=" + id + "\">" + name + "</a>\n"
                + "WH.Gatherer.addData(" + gathererType + ", 0, " + byId.ToString(Newtonsoft.Json.Formatting.None) + ");\n"
                + (tooltipHtml ?? "");
        }

        private static String SynthesizePageFromTooltipJson(String json, String type, int id)
        {
            if (String.IsNullOrWhiteSpace(json) || IsChallengePage(json))
                return null;
            try
            {
                JObject data = JObject.Parse(json);
                if (data["error"] != null)
                    return null;
                return SynthesizeEntityPage("tooltip-json", type, id,
                    (String)data["name"],
                    data["quality"] != null ? data["quality"].ToString() : null,
                    (String)data["icon"],
                    (String)data["tooltip"]);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Definitive "this ID does not exist" from the tooltip
        // host: HTTP 404, or a JSON error record. Anything else
        // (challenge page, empty body, network failure) is
        // inconclusive and must not label a real entity as
        // not found.
        private static bool IsTooltipNotFound(String json, int status)
        {
            if (status == 404)
                return true;
            if (String.IsNullOrWhiteSpace(json) || IsChallengePage(json))
                return false;
            try
            {
                JObject data = JObject.Parse(json);
                return data["error"] != null
                    && String.IsNullOrWhiteSpace((String)data["name"]);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static String SynthesizePageFromXml(String xml, String type, int id)
        {
            if (String.IsNullOrWhiteSpace(xml) || IsChallengePage(xml))
                return null;
            String name = ExtractXmlTag(xml, "name");
            if (String.IsNullOrWhiteSpace(name))
                return null;
            // XML quality is <quality id="5">Legendary</quality>:
            // the numeric id is what the parsers expect.
            Match qualityMatch = Regex.Match(xml, "<quality[^>]*id=\"([0-9]+)\"");
            return SynthesizeEntityPage("xml", type, id, name,
                qualityMatch.Success ? qualityMatch.Groups[1].Value : ExtractXmlTag(xml, "quality"),
                ExtractXmlTag(xml, "icon"),
                ExtractXmlTag(xml, "htmlTooltip"));
        }

        private static String ExtractXmlTag(String xml, String tag)
        {
            Match match = Regex.Match(xml,
                "<" + tag + "(?:\\s[^>]*)?>(?:<!\\[CDATA\\[)?(.*?)(?:\\]\\]>)?</" + tag + ">",
                RegexOptions.Singleline);
            if (!match.Success)
                return null;
            String value = match.Groups[1].Value.Trim();
            return value == "" ? null : value;
        }

        // Real Wowhead content signals. A page carrying any of
        // these IS the real page, even when anti-bot script
        // names also appear in it: Wowhead keeps the WAF /
        // DataDome scripts embedded in every served page, so a
        // rendered full page (400-800k chars from headless
        // Chrome/Brave) contains "aws-waf", "datadome" and even
        // challenge script references alongside the entity
        // data. The old marker-only check rejected those real
        // pages as "anti-bot challenge" and loot was skipped.
        private static bool HasRealPageContent(String html)
        {
            String[] signals = {
                "Gatherer.addData", "g_listviews", "new Listview",
                "database-detail-page", "listview-mode-default",
                "WH.Gatherer", "g_npcs", "g_items", "g_objects",
                "g_quests", "g_spells", "g_zones",
            };
            foreach (String signal in signals)
                if (html.IndexOf(signal, StringComparison.Ordinal) >= 0)
                    return true;
            return false;
        }

        public static bool IsChallengePage(String html)
        {
            if (String.IsNullOrWhiteSpace(html))
                return false;
            // Real content wins over any marker (see above).
            if (HasRealPageContent(html))
                return false;
            // Only strong interstitial markers count, and only
            // on a page without real content. Weak names such as
            // "aws-waf", "awswaf" and "datadome" appear in the
            // scripts of every normal Wowhead page and must
            // never mark a page as a challenge by themselves.
            String[] markers = {
                "gokuProps", "challenge.js", "token.awswaf.com",
                "challenge-platform", "cf-chl",
                "Just a moment", "verify you are human",
                "captcha-delivery", "px-captcha",
            };
            foreach (String marker in markers)
                if (html.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        // True when Wowhead did not serve the real page: any HTTP
        // error or an anti-bot challenge. Callers must report this
        // instead of "unexpected page format".
        public static bool IsFetchBlocked(String html)
        {
            return LastFetchStatus >= 400 || LastFetchStatus == 202
                || LastFetchWasChallenge || IsChallengePage(html);
        }

        public static bool IsNotFoundPage(String html)
        {
            if (String.IsNullOrWhiteSpace(html))
                return false;
            // Same false-positive guard as IsChallengePage: a
            // rendered real page can embed generic strings such
            // as "Page Not Found" in its scripts/templates.
            if (HasRealPageContent(html)
                && html.IndexOf("database-detail-page-not-found-message", StringComparison.OrdinalIgnoreCase) < 0)
                return false;
            return html.IndexOf("database-detail-page-not-found-message", StringComparison.OrdinalIgnoreCase) >= 0
                || html.IndexOf("inputbox-error", StringComparison.OrdinalIgnoreCase) >= 0
                || html.IndexOf("Page Not Found", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Wowhead Gatherer type numbers used in
        // WH.Gatherer.addData(type, locale, { "id": {...} }).
        private static int GathererTypeFor(String typeOrCollection)
        {
            switch (typeOrCollection)
            {
                case "npc": case "g_npcs": return 1;
                case "object": case "g_objects": return 2;
                case "item": case "g_items": return 3;
                case "spell": case "g_spells": return 4;
                case "quest": case "g_quests": return 5;
                case "zone": case "g_zones": return 7;
                default: return 0;
            }
        }

        private static String CollectionFor(String type)
        {
            switch (type)
            {
                case "npc": return "g_npcs";
                case "object": return "g_objects";
                case "item": return "g_items";
                case "spell": return "g_spells";
                case "quest": return "g_quests";
                case "zone": return "g_zones";
                default: return "";
            }
        }

        public static bool HasEntityLink(String html, String type, int id)
        {
            if (String.IsNullOrEmpty(html))
                return false;
            // Canonical/og links: /wotlk/item=49623/shadowmourne,
            // also bare item=49623 in embedded JSON/markup.
            if (Regex.IsMatch(html, Regex.Escape(type) + "=" + id + "(?![0-9])"))
                return true;
            String collection = CollectionFor(type);
            if (collection != "" && html.IndexOf(collection + "[" + id + "]", StringComparison.Ordinal) >= 0)
                return true;
            return ExtractGathererData(html, type, id) != null;
        }

        public static String DescribeFetchFailure(String url)
        {
            if (LastFetchStatus == 404)
                return "Wowhead page not found: " + url + " (check the selected type and ID)";
            if (LastFetchWasChallenge || LastFetchStatus == 202 || LastFetchStatus == 403
                || LastFetchStatus == 405 || LastFetchStatus == 429 || LastFetchStatus == 503)
                return "Wowhead blocked the request (HTTP " + LastFetchStatus +
                    ", anti-bot challenge): " + url +
                    " - wait a few minutes, open the page once in your browser, then parse again (one ID at a time)";
            if (!String.IsNullOrEmpty(LastFetchError))
                return "could not load " + url + " (" + LastFetchError + ")";
            return "Wowhead page not found or empty: " + url + " (check the selected type and ID)";
        }

        // Current pages ship entity records as
        // WH.Gatherer.addData(3, 0, {"49623":{...}}) instead of
        // g_items[49623]. Extract that record, normalizing
        // name_enus/tag_enus/description_enus to name/tag/description.
        public static String ExtractGathererData(String html, String typeOrCollection, int id)
        {
            int gathererType = GathererTypeFor(typeOrCollection);
            if (String.IsNullOrEmpty(html) || gathererType == 0)
                return null;

            MatchCollection blocks = Regex.Matches(html,
                "Gatherer\\.addData\\(\\s*" + gathererType + "\\s*,\\s*\\d+\\s*,");
            foreach (Match block in blocks)
            {
                int from = block.Index + block.Length;
                int next = html.IndexOf("Gatherer.addData", from, StringComparison.Ordinal);
                int limit = next >= 0 ? next : html.Length;
                String[] keys = { "\"" + id + "\":", "'" + id + "':", id + ":" };
                foreach (String key in keys)
                {
                    int at = html.IndexOf(key, from, StringComparison.Ordinal);
                    if (at < 0 || at >= limit)
                        continue;
                    int start = html.IndexOf('{', at + key.Length);
                    if (start < 0 || start >= limit || start - at > key.Length + 8)
                        continue;
                    String record = ExtractBalanced(html, start, '{', '}');
                    if (record == null)
                        continue;
                    if (record.IndexOf("\"name\"", StringComparison.Ordinal) < 0)
                        record = Regex.Replace(record, "([\"'])name_[a-z]{4}\\1\\s*:", "\"name\":");
                    if (record.IndexOf("\"tag\"", StringComparison.Ordinal) < 0)
                        record = Regex.Replace(record, "([\"'])tag_[a-z]{4}\\1\\s*:", "\"tag\":");
                    if (record.IndexOf("\"description\"", StringComparison.Ordinal) < 0)
                        record = Regex.Replace(record, "([\"'])description_[a-z]{4}\\1\\s*:", "\"description\":");
                    return record;
                }
            }
            return null;
        }

        // Entity data has appeared as $.extend(g_npcs[ID], {...}),
        // g_npcs[ID] = {...}, g_npcs.add(ID, {...}) and, on
        // current pages, only inside WH.Gatherer.addData(...).
        // Extract the balanced object instead of a greedy regex.
        public static String ExtractEntityData(String html, String collection, int id)
        {
            if (String.IsNullOrEmpty(html))
                return null;
            String[] anchors = {
                "$.extend(" + collection + "[" + id + "],",
                collection + "[" + id + "] =",
                collection + "[" + id + "]=",
                collection + ".add(" + id + ",",
                collection + ".add(" + id + ", ",
            };
            foreach (String anchor in anchors)
            {
                int at = html.IndexOf(anchor, StringComparison.Ordinal);
                if (at < 0) continue;
                int start = html.IndexOf('{', at + anchor.Length);
                if (start >= 0 && start - at < anchor.Length + 16)
                    return ExtractBalanced(html, start, '{', '}');
            }
            return ExtractGathererData(html, collection, id);
        }

        public static String GetWowheadUrl(String type, String id)
        {
            if (type != "")
                return Entities.Entity.GetWowheadBaseUrl() + "/" + type + "=" + id;
            else
                return Entities.Entity.GetWowheadBaseUrl() + "/" + id;
        }

        // Current Wowhead pages embed listview rows in several
        // shapes:
        //   g_listviews.drops.data = [ ... ];
        //   g_listviews['dropped-by'] = {template: 'npc', ..., data: [ ... ]};
        //   new Listview({template: 'npc', id: 'dropped-by', ..., data: [ ... ]});
        //   JSON script: {"id":"dropped-by", ..., "data":[ ... ]}
        // The data array can sit far behind the id (long column
        // config), so search a wide window but stop if another
        // listview id starts first. Returns null when absent.
        public static String ExtractListviewData(String html, String id)
        {
            if (String.IsNullOrEmpty(html))
                return null;

            String[] anchors =
            {
                "g_listviews." + id + ".data",
                "g_listviews['" + id + "'].data",
                "g_listviews[\"" + id + "\"].data",
                "g_listviews['" + id + "']",
                "g_listviews[\"" + id + "\"]",
                "id: '" + id + "'",
                "id:'" + id + "'",
                "id: \"" + id + "\"",
                "id:\"" + id + "\"",
                "\"id\":\"" + id + "\"",
                "\"id\": \"" + id + "\"",
            };

            foreach (String anchor in anchors)
            {
                int at = html.IndexOf(anchor, StringComparison.Ordinal);
                while (at >= 0)
                {
                    // Direct assignment: g_listviews.drops.data = [ ... ];
                    if (anchor.EndsWith(".data", StringComparison.Ordinal))
                    {
                        int eq = html.IndexOf('=', at + anchor.Length);
                        int arr = eq >= 0 ? html.IndexOf('[', eq) : -1;
                        if (arr >= 0 && arr - at < anchor.Length + 40)
                        {
                            String direct = ExtractBalanced(html, arr, '[', ']');
                            if (direct != null)
                                return direct;
                        }
                    }
                    else
                    {
                        // Bound the search to this listview only: the
                        // balanced new Listview({ ... }) object when
                        // there is one, otherwise up to the next
                        // listview. Column config inside the object
                        // (extraCols: [{id: 'count', ...}, ...]) must
                        // NOT be mistaken for another listview - that
                        // is what made drops/loot come back empty.
                        String scope = null;
                        int listviewAt = at > 0
                            ? html.LastIndexOf("new Listview", at, StringComparison.Ordinal)
                            : -1;
                        if (listviewAt >= 0 && at - listviewAt < 2000)
                        {
                            int brace = html.IndexOf('{', listviewAt);
                            if (brace >= 0 && brace < at)
                                scope = ExtractBalanced(html, brace, '{', '}');
                        }
                        if (scope == null)
                        {
                            int nextListview = html.IndexOf("new Listview",
                                at + anchor.Length, StringComparison.Ordinal);
                            int scopeEnd = nextListview >= 0
                                ? nextListview
                                : Math.Min(html.Length, at + 60000);
                            scope = html.Substring(at, scopeEnd - at);
                        }

                        String array = ExtractDataArrayFromScope(scope);
                        if (array != null)
                            return array;
                    }
                    at = html.IndexOf(anchor, at + anchor.Length, StringComparison.Ordinal);
                }
            }
            return null;
        }

        // The rows array of a listview object: data: [ {...}, ... ].
        // It normally sits after the column config, so prefer the
        // last data array whose rows carry an id field.
        private static String ExtractDataArrayFromScope(String scope)
        {
            if (String.IsNullOrEmpty(scope))
                return null;
            String best = null;
            foreach (String dataKey in new String[] { "data:", "\"data\":", "data =" })
            {
                int at = scope.IndexOf(dataKey, StringComparison.Ordinal);
                while (at >= 0)
                {
                    int arr = scope.IndexOf('[', at + dataKey.Length);
                    if (arr >= 0 && arr - at < dataKey.Length + 30)
                    {
                        String array = ExtractBalanced(scope, arr, '[', ']');
                        if (array != null && array.Length > 2
                            && (array.IndexOf("\"id\"", StringComparison.Ordinal) >= 0
                                || array.IndexOf("id:", StringComparison.Ordinal) >= 0))
                            best = array;
                        else if (array != null && best == null)
                            best = array;
                    }
                    at = scope.IndexOf(dataKey, at + dataKey.Length, StringComparison.Ordinal);
                }
            }
            return best;
        }

        public static String ExtractListviewTemplate(String html, String id)
        {
            if (String.IsNullOrEmpty(html))
                return null;

            Match match = Regex.Match(html,
                "g_listviews(?:\\." + Regex.Escape(id) + "|\\[\\s*['\"]" + Regex.Escape(id) +
                "['\"]\\s*\\])\\s*=\\s*\\{[^}]*?template:\\s*'([^']+)'");
            if (match.Success)
                return match.Groups[1].Value;

            match = Regex.Match(html,
                "new Listview\\(\\{template:\\s*'([^']+)',\\s*id:\\s*['\"]" +
                Regex.Escape(id) + "['\"]");
            if (match.Success)
                return match.Groups[1].Value;

            // JSON script shape: {"id":"starts","template":"npc",...}
            // in either key order, close to the id.
            int at = html.IndexOf("\"" + id + "\"", StringComparison.Ordinal);
            while (at >= 0)
            {
                int from = Math.Max(0, at - 300);
                String window = html.Substring(from, Math.Min(900, html.Length - from));
                match = Regex.Match(window, "\"template\"\\s*:\\s*\"([^\"]+)\"");
                if (match.Success)
                    return match.Groups[1].Value;
                at = html.IndexOf("\"" + id + "\"", at + id.Length + 2, StringComparison.Ordinal);
            }
            return null;
        }

        public static int ExtractListviewTotalCount(String html, String id)
        {
            if (String.IsNullOrEmpty(html))
                return 0;

            // The first mention of the id can be a tab/link far from
            // the listview config, and _totalCount can sit behind a
            // long column config: check every id occurrence, bounded
            // by the next listview.
            String[] anchors =
            {
                "id: '" + id + "'",
                "id:'" + id + "'",
                "id: \"" + id + "\"",
                "\"id\":\"" + id + "\"",
                "\"id\": \"" + id + "\"",
                "'" + id + "'",
                "\"" + id + "\"",
            };
            foreach (String anchor in anchors)
            {
                int at = html.IndexOf(anchor, StringComparison.Ordinal);
                while (at >= 0)
                {
                    int nextListview = html.IndexOf("new Listview",
                        at + anchor.Length, StringComparison.Ordinal);
                    int windowEnd = nextListview >= 0
                        ? nextListview
                        : Math.Min(html.Length, at + 60000);
                    String window = html.Substring(at, windowEnd - at);
                    Match match = Regex.Match(window,
                        "(?:_totalCount|totalCount)[\"']?\\s*:\\s*([0-9]+)");
                    int total;
                    if (match.Success && Int32.TryParse(match.Groups[1].Value, out total)
                        && total > 0)
                        return total;
                    at = html.IndexOf(anchor, at + anchor.Length, StringComparison.Ordinal);
                }
            }
            return 0;
        }

        private static String ExtractBalanced(String text, int start, char open, char close)
        {
            int depth = 0;
            bool inString = false;
            char quote = '\0';
            for (int i = start; i < text.Length; ++i)
            {
                char c = text[i];
                if (inString)
                {
                    if (c == '\\')
                        ++i;
                    else if (c == quote)
                        inString = false;
                    continue;
                }
                if (c == '\'' || c == '"')
                {
                    inString = true;
                    quote = c;
                }
                else if (c == open)
                    ++depth;
                else if (c == close && --depth == 0)
                    return text.Substring(start, i - start + 1);
            }
            return null;
        }

        private static readonly object SqlFileLock = new object();

        // Always save next to the .exe (bin\Debug\SQL when run from
        // Visual Studio), never relative to the working directory,
        // and create the folder + file up front so the output is
        // there even if parsing finds nothing.
        public static String GetFileNameForCurrentTime(String optionName)
        {
            String directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQL");
            Directory.CreateDirectory(directory);
            String fileName = Path.Combine(directory,
                DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + optionName + ".sql");
            lock (SqlFileLock)
            {
                if (!File.Exists(fileName))
                    File.WriteAllText(fileName,
                        "-- WowHeadParser (WotLK 3.3.5 / AzerothCore)\r\n" +
                        "-- Generated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n");
            }
            return fileName;
        }

        public static void AppendSql(String fileName, String text)
        {
            if (String.IsNullOrEmpty(fileName) || String.IsNullOrEmpty(text))
                return;
            String normalized = RemoveBlankLines(text);
            if (normalized.Length == 0)
                return;
            lock (SqlFileLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fileName));
                File.AppendAllText(fileName, normalized);
            }
        }

        // Every writer wraps its block in extra newlines (Range/Zone add
        // "\r\n" around the entity SQL, each builder ends with a newline and
        // the entities add one more), so the .sql file came out full of
        // blank lines. All writes go through AppendSql, so normalize here:
        // drop blank lines and use CRLF everywhere. A blank line inside a
        // quoted string value is kept, and comment lines never affect the
        // quote tracking (their apostrophes are not string delimiters).
        private static String RemoveBlankLines(String text)
        {
            String[] lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            StringBuilder result = new StringBuilder();
            Boolean inQuote = false;
            foreach (String line in lines)
            {
                if (!inQuote && line.Trim().Length == 0)
                    continue;
                result.Append(line).Append("\r\n");
                if (!line.TrimStart().StartsWith("--"))
                {
                    for (int i = 0; i < line.Length; i++)
                    {
                        if (line[i] != '\'')
                            continue;
                        if (inQuote && i + 1 < line.Length && line[i + 1] == '\'')
                        {
                            i++; // escaped quote inside the string
                            continue;
                        }
                        inQuote = !inQuote;
                    }
                }
            }
            return result.ToString();
        }

        public static List<String> ExtractListJsonFromWithPattern(String input, String pattern)
        {
            Regex parseJSonRegex = new Regex(pattern);
            MatchCollection jSonMatch = parseJSonRegex.Matches(input);

            List<String> returnList = new List<String>();
            foreach (Match match in jSonMatch)
            {
                if (match.Success != true)
                    continue;

                short i = 0;
                foreach (Group group in match.Groups)
                {
                    if (i++ != 0)
                        returnList.Add(group.Value);
                }
            }

            return returnList;
        }

        public static String ExtractJsonFromWithPattern(String input, String pattern, int groupIndex = 0)
        {
            List<String> extractedValues = ExtractListJsonFromWithPattern(input, pattern);

            if (extractedValues.Count <= groupIndex)
                return null;

            String jsonString = extractedValues[groupIndex];

            jsonString = jsonString.Replace("undefined",    "\"undefined\"");
            jsonString = jsonString.Replace("[,1]",         "[0,1]");
            jsonString = jsonString.Replace("[1,]",         "[1,0]");
            jsonString = jsonString.Replace("[,0]",         "[0,0]");
            jsonString = jsonString.Replace("[0,]",         "[0,0]");
            jsonString = jsonString.Replace("[,-1]",        "[0,-1]");
            jsonString = jsonString.Replace("[-1,]",        "[-1,0]");

            jsonString = jsonString.Replace("'{",           "{");
            jsonString = jsonString.Replace("}'",           "}");

            // Npc loot specific
            jsonString = jsonString.Replace("modes:",       "\"modes\":");
            jsonString = jsonString.Replace("count:",       "\"count\":");
            jsonString = jsonString.Replace("pctstack:",    "\"pctstack\":");

            // Npc vendor specific
            jsonString = jsonString.Replace("standing:",    "\"standing\":");
            jsonString = jsonString.Replace("react:",       "\"react\":");
            jsonString = jsonString.Replace("stack:",       "\"stack\":");
            jsonString = jsonString.Replace("avail:",       "\"avail\":");
            jsonString = jsonString.Replace("cost:",        "\"cost\":");

            return jsonString;
        }

        public static String NormalizeFloat(float value)
        {
            float returnFloat = value;

            if (Math.Floor(value) > (value - 0.10f))
                returnFloat = (float)Math.Round(value);

            if (Math.Ceiling(value) < (value + 0.10f))
                returnFloat = (float)Math.Round(value);

            if (Math.Round(value) == 0 && value != 0)
                returnFloat = value;

            return returnFloat.ToString("F99").TrimEnd("0".ToCharArray()).Replace(",", ".").TrimEnd(".".ToCharArray());
        }

        public static Int32 GetUnixTimestamp()
        {
            return (Int32)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;
        }

        public static void LoadCurrencyTemplatesCSV()
        {
            if (m_currencyTemplate != null)
                return;

            m_currencyTemplate = new Dictionary<UInt32, CurrencyTypesEntry>();

            List<String> allLines = new List<String>(File.ReadAllLines("Ressources/CurrencyTypes.db2.csv"));

            allLines.RemoveAt(0);

            foreach (String line in allLines)
            {
                CurrencyTypesEntry currencyTemplate = new CurrencyTypesEntry();
                String[] values = line.Split(',');

                int index = 0;
                currencyTemplate.ID                         = Convert.ToUInt32(values[index++]);
                currencyTemplate.Name                       = values[index++];
                currencyTemplate.Description                = values[index++];
                currencyTemplate.CategoryID                 = Convert.ToByte(values[index++]);
                currencyTemplate.InventoryIconFileDataID    = Convert.ToUInt32(values[index++]);
                currencyTemplate.SpellWeight                = Convert.ToUInt32(values[index++]);
                currencyTemplate.SpellCategory              = Convert.ToByte(values[index++]);
                currencyTemplate.MaxQty                     = Convert.ToUInt32(values[index++]);
                currencyTemplate.MaxEarnablePerWeek         = Convert.ToUInt32(values[index++]);
                currencyTemplate.Quality                    = Convert.ToByte(values[index++]);
                currencyTemplate.FactionID                  = Convert.ToUInt32(values[index++]);
                currencyTemplate.ItemGroupSoundsID          = Convert.ToByte(values[index++]);
                currencyTemplate.XpQuestDifficulty          = Convert.ToByte(values[index++]);
                currencyTemplate.AwardConditionID           = Convert.ToUInt32(values[index++]);
                currencyTemplate.MaxQtyWorldStateID         = Convert.ToUInt32(values[index++]);
                currencyTemplate.Flags0                     = Convert.ToUInt32(values[index++]);
                currencyTemplate.Flags1                     = Convert.ToUInt32(values[index++]);

                m_currencyTemplate.Add(currencyTemplate.ID, currencyTemplate);
            }
        }

        public static void LoadItemExtendedCostDb2CSV()
        {
            if (m_itemExtendedCost != null)
                return;

            m_itemExtendedCost = new List<ItemExtendedCostEntry>();

            List<String> allLines = new List<String>(File.ReadAllLines("Ressources/ItemExtendedCost.db2.csv"));

            allLines.RemoveAt(0);

            foreach (String line in allLines)
            {
                ItemExtendedCostEntry extendedCost = new ItemExtendedCostEntry();
                String[] values = line.Split(',');
                List<UInt32> intValues = new List<UInt32>();

                foreach (String value in values)
                    intValues.Add(Convert.ToUInt32(value));

                extendedCost.RequiredItem                   = new List<UInt32>();
                extendedCost.RequiredItemCount              = new List<UInt16>();
                extendedCost.RequiredCurrency               = new List<UInt16>();
                extendedCost.RequiredCurrencyCount          = new List<UInt32>();

                extendedCost.ID                             = intValues[0];
                extendedCost.RequiredPersonalArenaRating    = (UInt16)intValues[1];
                extendedCost.RequiredArenaSlot              = (byte)intValues[2];
                extendedCost.RequirementFlags               = (byte)intValues[3];
                extendedCost.RequiredFactionId              = (byte)intValues[4];
                extendedCost.RequiredFactionStanding        = (byte)intValues[5];
                extendedCost.RequiredAchievement            = (byte)intValues[6];


                for (int i = 0; i < 5; ++i)
                    extendedCost.RequiredItem.Add(intValues[7 + i]);

                for (int i = 0; i < 5; ++i)
                    extendedCost.RequiredItemCount.Add((UInt16)intValues[12 + i]);

                for (int i = 0; i < 5; ++i)
                    extendedCost.RequiredCurrency.Add((UInt16)intValues[17 + i]);

                for (int i = 0; i < 5; ++i)
                    extendedCost.RequiredCurrencyCount.Add(intValues[22 + i]);

                m_itemExtendedCost.Add(extendedCost);
            }
        }

        public static UInt32 GetExtendedCostId(List<Int32> itemId, List<Int32> itemCount, List<Int32> currencyId, List<Int32> currencyCount)
        {
            if (itemId.Count != itemCount.Count)
                return 0;

            if (currencyId.Count != currencyCount.Count)
                return 0;

            if (itemId.Count == 0 && currencyId.Count == 0)
                return 0;

            // WotLK ItemExtendedCost ids cannot be derived from the
            // retail DB2 dumps this fork shipped with.
            return 0;

            foreach (ItemExtendedCostEntry extendedCostEntry in m_itemExtendedCost)
            {
                bool notMatch = false;

                for (int i = 0; i < 5; ++i)
                {
                    if (itemId.Count < (i + 1))
                        break;

                    if (extendedCostEntry.RequiredItem[i] != itemId[i])
                    {
                        notMatch = true;
                        break;
                    }

                    if (extendedCostEntry.RequiredItemCount[i] != itemCount[i])
                    {
                        notMatch = true;
                        break;
                    }
                }

                if (notMatch)
                    continue;

                for (int i = 0; i < 5; ++i)
                {
                    if (currencyId.Count < (i + 1))
                        break;

                    if (extendedCostEntry.RequiredCurrency[i] != currencyId[i])
                    {
                        notMatch = true;
                        break;
                    }

                    int precision = (int)m_currencyTemplate[extendedCostEntry.RequiredCurrency[i]].GetPrecision();
                    if (extendedCostEntry.RequiredCurrencyCount[i] != (currencyCount[i] * precision))
                    {
                        notMatch = true;
                        break;
                    }
                }

                if (!notMatch)
                    return extendedCostEntry.ID;
            }

            return 0;
        }

        public static void LoadPlayerConditionDb2CSV()
        {
            if (m_playerConditions != null)
                return;

            m_playerConditions = new List<PlayerConditionEntry>();

            List<String> allLines = new List<String>(File.ReadAllLines("Ressources/PlayerCondition.db2.csv"));

            allLines.RemoveAt(0);

            foreach (String line in allLines)
            {
                PlayerConditionEntry playerCondition = new PlayerConditionEntry();
                String[] values = line.Split(',');

                playerCondition.PrevQuestID = new List<Int32>();

                playerCondition.ID              = Convert.ToInt32(values[0]);
                playerCondition.PrevQuestLogic  = Convert.ToInt32(values[13]);

                for (int i = 0; i < 4; ++i)
                    playerCondition.PrevQuestID.Add(Convert.ToInt32(values[75 + i]));

                m_playerConditions.Add(playerCondition);
            }
        }

        enum PrevQuestLogicFlags
        {
            Unk1                = 0x00001,
            TrackingQuestId1    = 0x10000,
            TrackingQuestId2    = 0x20000
        };

        public static Int32 GetPlayerConditionForTreasure(UInt32 questId)
        {
            LoadPlayerConditionDb2CSV();

            foreach (PlayerConditionEntry playerCondition in m_playerConditions)
            {
                if ((playerCondition.PrevQuestLogic & (int)PrevQuestLogicFlags.TrackingQuestId1) != 0)
                    if (playerCondition.PrevQuestID[0] == questId)
                        return playerCondition.ID;

                if ((playerCondition.PrevQuestLogic & (int)PrevQuestLogicFlags.TrackingQuestId2) != 0)
                    if (playerCondition.PrevQuestID[1] == questId)
                        return playerCondition.ID;
            }

            return 0;
        }

        public static UInt32 GetClassMaskFromClassId(String strClassId)
        {
            UInt32 classId = UInt32.Parse(strClassId);
            return Convert.ToUInt32(Math.Pow(2, classId - 1));
        }

        public static void LoadBaseHps()
        {
            if (m_baseHpForLevelAndClass != null)
                return;

            List<String> BaseHpGts = new List<String>()
            {
                "NpcTotalHp.txt",
                "NpcTotalHpExp1.txt",
                "NpcTotalHpExp2.txt",
                "NpcTotalHpExp3.txt",
                "NpcTotalHpExp4.txt",
                "NpcTotalHpExp5.txt",
                "NpcTotalHpExp6.txt",
            };

            m_baseHpForLevelAndClass = new Dictionary<int, Dictionary<int, Dictionary<int, float>>>();

            for (int i = 0; i < BaseHpGts.Count; ++i)
            {
                List<String> allLines = new List<String>(File.ReadAllLines("Ressources/" + BaseHpGts[i]));

                allLines.RemoveAt(0);
                m_baseHpForLevelAndClass.Add(i, new Dictionary<int, Dictionary<int, float>>());

                for (int rowClassIndex = 0; rowClassIndex < allLines.Count; ++rowClassIndex)
                {
                    String[] values = allLines[rowClassIndex].Split('\t');
                    int level = int.Parse(values[0]);

                    m_baseHpForLevelAndClass[i].Add(level, new Dictionary<int, float>());
                    m_baseHpForLevelAndClass[i][level].Add((int)UnitClass.UNIT_CLASS_ROGUE,  float.Parse(values[1].Replace(".", ",")));
                    m_baseHpForLevelAndClass[i][level].Add((int)UnitClass.UNIT_CLASS_MAGE,   float.Parse(values[4].Replace(".", ",")));
                    m_baseHpForLevelAndClass[i][level].Add((int)UnitClass.UNIT_CLASS_PALADIN,float.Parse(values[5].Replace(".", ",")));
                    m_baseHpForLevelAndClass[i][level].Add((int)UnitClass.UNIT_CLASS_WARRIOR,float.Parse(values[9].Replace(".", ",")));
                }
            }
        }

        public static String GetHealthModifier(float currentHealth, int exp, int level, int classIndex)
        {
            LoadBaseHps();

            float baseHp = m_baseHpForLevelAndClass[exp][level][classIndex];

            return NormalizeFloat(currentHealth / baseHp);
        }

        private static List<ItemExtendedCostEntry> m_itemExtendedCost = null;
        private static List<PlayerConditionEntry> m_playerConditions = null;
        private static Dictionary<UInt32, CurrencyTypesEntry> m_currencyTemplate = null;
        //                        Exp             Level           Class
        private static Dictionary<int, Dictionary<int, Dictionary<int, float>>> m_baseHpForLevelAndClass;
    }
}
