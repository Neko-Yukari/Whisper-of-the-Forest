using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Xml;
using Steamworks;

namespace WhisperOfTheForest.Tools.WorkshopUploader
{
    internal static class Program
    {
        private const uint DefaultRimWorldAppId = 294100u;
        private const long MaxPreviewBytes = 1024L * 1024L;
        private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan CreateTimeout = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan SubmitTimeout = TimeSpan.FromMinutes(15);

        private sealed class Options
        {
            public string PackageDir;
            public string GameRoot = @"E:\SteamLibrary\steamapps\common\RimWorld";
            public uint AppId = DefaultRimWorldAppId;
            public ulong? PublishedFileIdOverride;
            public string WriteIdTo;
            public string ChangeNote;
            public string Visibility = "preserve";
            public bool DryRun;
            public bool UpdateTitle;
            public bool UpdateDescription;
            public bool SkipPreview;
            public bool SkipTags;
        }

        private sealed class ModMetadata
        {
            public string Name;
            public string Version;
            public string Description;
            public List<string> SupportedVersions = new List<string>();
        }

        private sealed class RemoteItemInfo
        {
            public bool Found;
            public string Title;
            public ulong OwnerSteamId;
            public ERemoteStoragePublishedFileVisibility Visibility;
            public DateTime UpdatedUtc;
            public int FileSize;
            public List<string> Tags = new List<string>();
        }

        private static int Main(string[] args)
        {
            try
            {
                Options opts = ParseArgs(args);
                return Run(opts);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("WORKSHOP ERROR: " + ex.Message);
                return 1;
            }
        }

        private static Options ParseArgs(string[] args)
        {
            var opts = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                switch (arg)
                {
                    case "--package":
                        opts.PackageDir = RequireValue(args, ref i, arg);
                        break;
                    case "--game-root":
                        opts.GameRoot = RequireValue(args, ref i, arg);
                        break;
                    case "--app-id":
                        if (!uint.TryParse(RequireValue(args, ref i, arg), out opts.AppId) || opts.AppId == 0)
                            throw new ArgumentException("--app-id must be a positive unsigned integer.");
                        break;
                    case "--published-file-id":
                        if (!ulong.TryParse(RequireValue(args, ref i, arg), out ulong id))
                            throw new ArgumentException("--published-file-id must be an unsigned integer.");
                        opts.PublishedFileIdOverride = id;
                        break;
                    case "--write-id-to":
                        opts.WriteIdTo = RequireValue(args, ref i, arg);
                        break;
                    case "--change-note":
                        opts.ChangeNote = RequireValue(args, ref i, arg);
                        break;
                    case "--visibility":
                        opts.Visibility = RequireValue(args, ref i, arg).Trim().ToLowerInvariant();
                        break;
                    case "--dry-run":
                        opts.DryRun = true;
                        break;
                    case "--update-title":
                        opts.UpdateTitle = true;
                        break;
                    case "--update-description":
                        opts.UpdateDescription = true;
                        break;
                    case "--skip-preview":
                        opts.SkipPreview = true;
                        break;
                    case "--skip-tags":
                        opts.SkipTags = true;
                        break;
                    default:
                        throw new ArgumentException("Unknown argument: " + arg);
                }
            }

            if (string.IsNullOrWhiteSpace(opts.PackageDir))
            {
                throw new ArgumentException("Missing required argument: --package <dir>");
            }

            return opts;
        }

        private static string RequireValue(string[] args, ref int index, string flag)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Missing value for " + flag);
            }

            return args[++index];
        }

        private static int Run(Options opts)
        {
            string packageDir = Path.GetFullPath(opts.PackageDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!Directory.Exists(packageDir))
            {
                throw new DirectoryNotFoundException("Package directory not found: " + packageDir);
            }

            string aboutPath = Path.Combine(packageDir, "About", "About.xml");
            if (!File.Exists(aboutPath))
            {
                throw new FileNotFoundException("Missing About/About.xml in package directory.", aboutPath);
            }

            string previewPath = Path.Combine(packageDir, "About", "Preview.png");
            if (!opts.SkipPreview)
            {
                if (!File.Exists(previewPath))
                {
                    throw new FileNotFoundException("Missing About/Preview.png in package directory.", previewPath);
                }

                long previewLen = new FileInfo(previewPath).Length;
                if (previewLen >= MaxPreviewBytes)
                {
                    throw new InvalidOperationException($"About/Preview.png is {previewLen} bytes (must be < {MaxPreviewBytes}).");
                }
            }

            ModMetadata meta = ReadMetadata(aboutPath);
            string changeNote = string.IsNullOrWhiteSpace(opts.ChangeNote) ? "v" + meta.Version : opts.ChangeNote.Trim();
            ulong publishedFileId = ResolvePublishedFileId(packageDir, opts.PublishedFileIdOverride);
            bool creating = publishedFileId == 0;

            ERemoteStoragePublishedFileVisibility? targetVisibility = ParseVisibility(opts.Visibility, creating);

            string nativeDll = Path.Combine(Path.GetFullPath(opts.GameRoot), "steam_api64.dll");
            if (!File.Exists(nativeDll))
            {
                throw new FileNotFoundException("RimWorld steam_api64.dll not found at: " + nativeDll, nativeDll);
            }

            RegisterSteamNativeResolver(nativeDll);

            Environment.SetEnvironmentVariable("SteamAppId", opts.AppId.ToString());
            Environment.SetEnvironmentVariable("SteamGameId", opts.AppId.ToString());

            if (!Packsize.Test())
            {
                throw new InvalidOperationException("Steamworks.NET Packsize.Test() failed.");
            }

            ESteamAPIInitResult initResult = SteamAPI.InitEx(out string initErr);
            if (initResult != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                throw new InvalidOperationException(
                    $"SteamAPI.InitEx failed ({initResult}): {initErr}. Ensure desktop Steam is running and signed in under the same Windows elevation level.");
            }

            try
            {
                CSteamID currentUser = SteamUser.GetSteamID();
                string persona = SteamFriends.GetPersonaName();
                AppId_t activeAppId = SteamUtils.GetAppID();
                Console.WriteLine($"Steamworks UGC initialized: appId={activeAppId.m_AppId}, user='{persona}' ({currentUser.m_SteamID})");

                RemoteItemInfo existing = null;
                if (!creating)
                {
                    existing = QueryExistingItem(new PublishedFileId_t(publishedFileId));
                    if (!existing.Found)
                    {
                        throw new InvalidOperationException(
                            $"Workshop item {publishedFileId} could not be queried from Steam (check PublishedFileId and account access).");
                    }

                    Console.WriteLine(
                        $"Existing Workshop item {publishedFileId}: title='{existing.Title}', owner={existing.OwnerSteamId}, visibility={FormatVisibility(existing.Visibility)}, updated={existing.UpdatedUtc:yyyy-MM-dd HH:mm:ss}Z, tags=[{string.Join(", ", existing.Tags)}]");

                    if (existing.OwnerSteamId != 0 && existing.OwnerSteamId != currentUser.m_SteamID)
                    {
                        throw new InvalidOperationException(
                            $"Current Steam account ({currentUser.m_SteamID}) does not own Workshop item {publishedFileId} (owner={existing.OwnerSteamId}).");
                    }
                }

                List<string> mergedTags = BuildTags(meta, existing);
                bool willSetTitle = creating || opts.UpdateTitle;
                bool willSetDescription = creating || opts.UpdateDescription;
                bool willSetPreview = !opts.SkipPreview;
                bool willSetTags = !opts.SkipTags;

                Console.WriteLine("Upload plan:");
                Console.WriteLine($"  Mode:        {(creating ? "CREATE new item" : "UPDATE item " + publishedFileId)}");
                Console.WriteLine($"  Content:     {packageDir}");
                Console.WriteLine($"  ChangeNote:  {changeNote}");
                Console.WriteLine($"  Title:       {(willSetTitle ? meta.Name : "(preserve existing)")}");
                Console.WriteLine($"  Description: {(willSetDescription ? $"({meta.Description.Length} chars from About.xml)" : "(preserve existing)")}");
                Console.WriteLine($"  Preview:     {(willSetPreview ? previewPath : "(preserve existing)")}");
                Console.WriteLine($"  Tags:        {(willSetTags ? "[" + string.Join(", ", mergedTags) + "]" : "(preserve existing)")}");
                Console.WriteLine($"  Visibility:  {(targetVisibility.HasValue ? FormatVisibility(targetVisibility.Value) : "(preserve existing)")}");

                if (opts.DryRun)
                {
                    Console.WriteLine("DRY RUN OK: Steamworks UGC API verified, no changes submitted.");
                    return 0;
                }

                if (creating)
                {
                    publishedFileId = CreateWorkshopItem(activeAppId, out bool needLegalOnCreate);
                    Console.WriteLine($"Created Workshop item: {publishedFileId}");
                    PersistPublishedFileId(packageDir, opts.WriteIdTo, publishedFileId);
                    if (needLegalOnCreate)
                    {
                        Console.WriteLine("WARNING: Steam requires accepting the Workshop Legal Agreement: https://steamcommunity.com/sharedfiles/workshoplegalagreement");
                    }
                }

                var pfid = new PublishedFileId_t(publishedFileId);
                UGCUpdateHandle_t updateHandle = SteamUGC.StartItemUpdate(activeAppId, pfid);
                if (updateHandle == UGCUpdateHandle_t.Invalid)
                {
                    throw new InvalidOperationException("SteamUGC.StartItemUpdate returned Invalid handle.");
                }

                if (willSetTitle && !SteamUGC.SetItemTitle(updateHandle, meta.Name))
                    throw new InvalidOperationException("SteamUGC.SetItemTitle failed.");

                if (willSetDescription && !SteamUGC.SetItemDescription(updateHandle, meta.Description))
                    throw new InvalidOperationException("SteamUGC.SetItemDescription failed.");

                if (targetVisibility.HasValue && !SteamUGC.SetItemVisibility(updateHandle, targetVisibility.Value))
                    throw new InvalidOperationException("SteamUGC.SetItemVisibility failed.");

                if (willSetPreview && !SteamUGC.SetItemPreview(updateHandle, previewPath))
                    throw new InvalidOperationException("SteamUGC.SetItemPreview failed.");

                if (willSetTags && !SteamUGC.SetItemTags(updateHandle, mergedTags))
                    throw new InvalidOperationException("SteamUGC.SetItemTags failed.");

                if (!SteamUGC.SetItemContent(updateHandle, packageDir))
                    throw new InvalidOperationException("SteamUGC.SetItemContent failed.");

                SubmitItemUpdateResult_t submitResult = SubmitUpdateAndWait(updateHandle, changeNote);
                if (submitResult.m_eResult != EResult.k_EResultOK)
                {
                    throw new InvalidOperationException($"SteamUGC.SubmitItemUpdate failed: {submitResult.m_eResult}");
                }

                if (submitResult.m_bUserNeedsToAcceptWorkshopLegalAgreement)
                {
                    Console.WriteLine("WARNING: Steam requires accepting the Workshop Legal Agreement before the item becomes visible: https://steamcommunity.com/sharedfiles/workshoplegalagreement");
                }

                ulong finalId = submitResult.m_nPublishedFileId.m_PublishedFileId != 0
                    ? submitResult.m_nPublishedFileId.m_PublishedFileId
                    : publishedFileId;
                Console.WriteLine($"WORKSHOP OK: publishedfileid={finalId} version={meta.Version} url=https://steamcommunity.com/sharedfiles/filedetails/?id={finalId}");
                return 0;
            }
            finally
            {
                SteamAPI.Shutdown();
            }
        }

        private static void RegisterSteamNativeResolver(string nativeDllPath)
        {
            Assembly steamworksAsm = typeof(SteamAPI).Assembly;
            NativeLibrary.SetDllImportResolver(steamworksAsm, (libraryName, assembly, searchPath) =>
            {
                if (libraryName.Equals("steam_api64", StringComparison.OrdinalIgnoreCase)
                    || libraryName.Equals("steam_api64.dll", StringComparison.OrdinalIgnoreCase)
                    || libraryName.Equals("steam_api", StringComparison.OrdinalIgnoreCase))
                {
                    return NativeLibrary.Load(nativeDllPath);
                }

                return IntPtr.Zero;
            });
        }

        private static ModMetadata ReadMetadata(string aboutPath)
        {
            var doc = new XmlDocument();
            doc.Load(aboutPath);
            XmlElement root = doc.DocumentElement
                ?? throw new InvalidOperationException("Invalid About.xml: missing root element.");

            var meta = new ModMetadata
            {
                Name = root["name"]?.InnerText?.Trim() ?? string.Empty,
                Version = root["modVersion"]?.InnerText?.Trim() ?? "0.0.0",
                Description = root["description"]?.InnerText?.Trim() ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(meta.Name))
            {
                throw new InvalidOperationException("About.xml is missing <name>.");
            }

            XmlNode versionsNode = root["supportedVersions"];
            if (versionsNode != null)
            {
                foreach (XmlNode child in versionsNode.ChildNodes)
                {
                    if (child.NodeType == XmlNodeType.Element && child.Name == "li")
                    {
                        string ver = child.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(ver))
                        {
                            meta.SupportedVersions.Add(ver);
                        }
                    }
                }
            }

            if (meta.SupportedVersions.Count == 0)
            {
                throw new InvalidOperationException("About.xml must declare at least one <supportedVersions> entry.");
            }

            return meta;
        }

        private static ulong ResolvePublishedFileId(string packageDir, ulong? overrideId)
        {
            if (overrideId.HasValue)
            {
                return overrideId.Value;
            }

            string idFile = Path.Combine(packageDir, "About", "PublishedFileId.txt");
            if (!File.Exists(idFile))
            {
                return 0;
            }

            string raw = File.ReadAllText(idFile).Trim();
            if (string.IsNullOrEmpty(raw))
            {
                return 0;
            }

            if (!ulong.TryParse(raw, out ulong id))
            {
                throw new InvalidOperationException($"Invalid PublishedFileId in {idFile}: '{raw}'");
            }

            return id;
        }

        private static void PersistPublishedFileId(string packageDir, string writeIdTo, ulong id)
        {
            string idText = id.ToString();
            string pkgIdFile = Path.Combine(packageDir, "About", "PublishedFileId.txt");
            File.WriteAllText(pkgIdFile, idText);

            if (!string.IsNullOrWhiteSpace(writeIdTo))
            {
                string target = Path.GetFullPath(writeIdTo);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllText(target, idText);
            }
        }

        private static ERemoteStoragePublishedFileVisibility? ParseVisibility(string value, bool creating)
        {
            switch (value)
            {
                case "preserve":
                    return creating ? ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityUnlisted : (ERemoteStoragePublishedFileVisibility?)null;
                case "public":
                case "0":
                    return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic;
                case "friends":
                case "friendsonly":
                case "1":
                    return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityFriendsOnly;
                case "private":
                case "hidden":
                case "2":
                    return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPrivate;
                case "unlisted":
                case "3":
                    return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityUnlisted;
                default:
                    throw new ArgumentException("Invalid --visibility value: " + value + " (expected preserve|public|friends|private|unlisted)");
            }
        }

        private static string FormatVisibility(ERemoteStoragePublishedFileVisibility vis)
        {
            switch (vis)
            {
                case ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic:
                    return "Public (0)";
                case ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityFriendsOnly:
                    return "FriendsOnly (1)";
                case ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPrivate:
                    return "Private (2)";
                case ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityUnlisted:
                    return "Unlisted (3)";
                default:
                    return vis.ToString();
            }
        }

        private static List<string> BuildTags(ModMetadata meta, RemoteItemInfo existing)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddTag(string tag)
            {
                if (!string.IsNullOrWhiteSpace(tag) && seen.Add(tag.Trim()))
                {
                    result.Add(tag.Trim());
                }
            }

            // Preserve any extra tags manually added on Steam Workshop first, then ensure Mod + supportedVersions.
            if (existing != null)
            {
                foreach (string tag in existing.Tags)
                {
                    AddTag(tag);
                }
            }

            AddTag("Mod");
            foreach (string ver in meta.SupportedVersions)
            {
                AddTag(ver);
            }

            return result;
        }

        private static RemoteItemInfo QueryExistingItem(PublishedFileId_t pfid)
        {
            UGCQueryHandle_t query = SteamUGC.CreateQueryUGCDetailsRequest(new[] { pfid }, 1u);
            if (query == UGCQueryHandle_t.Invalid)
            {
                throw new InvalidOperationException("SteamUGC.CreateQueryUGCDetailsRequest returned Invalid handle.");
            }

            try
            {
                bool done = false;
                bool ioFail = false;
                SteamUGCQueryCompleted_t callbackResult = default;

                using var callResult = CallResult<SteamUGCQueryCompleted_t>.Create((res, fail) =>
                {
                    callbackResult = res;
                    ioFail = fail;
                    done = true;
                });

                SteamAPICall_t apiCall = SteamUGC.SendQueryUGCRequest(query);
                callResult.Set(apiCall);

                WaitForCallbacks(() => done, QueryTimeout, "QueryUGCDetails");
                if (ioFail || callbackResult.m_eResult != EResult.k_EResultOK || callbackResult.m_unNumResultsReturned == 0)
                {
                    return new RemoteItemInfo { Found = false };
                }

                if (!SteamUGC.GetQueryUGCResult(query, 0u, out SteamUGCDetails_t details) || details.m_eResult != EResult.k_EResultOK)
                {
                    return new RemoteItemInfo { Found = false };
                }

                var info = new RemoteItemInfo
                {
                    Found = true,
                    Title = details.m_rgchTitle ?? string.Empty,
                    OwnerSteamId = details.m_ulSteamIDOwner,
                    Visibility = details.m_eVisibility,
                    UpdatedUtc = DateTimeOffset.FromUnixTimeSeconds(details.m_rtimeUpdated).UtcDateTime,
                    FileSize = details.m_nFileSize
                };

                uint numTags = SteamUGC.GetQueryUGCNumTags(query, 0u);
                for (uint i = 0; i < numTags; i++)
                {
                    if (SteamUGC.GetQueryUGCTag(query, 0u, i, out string tag, 256u) && !string.IsNullOrWhiteSpace(tag))
                    {
                        info.Tags.Add(tag.Trim());
                    }
                }

                return info;
            }
            finally
            {
                SteamUGC.ReleaseQueryUGCRequest(query);
            }
        }

        private static ulong CreateWorkshopItem(AppId_t appId, out bool needsLegalAgreement)
        {
            bool done = false;
            bool ioFail = false;
            CreateItemResult_t callbackResult = default;

            using var callResult = CallResult<CreateItemResult_t>.Create((res, fail) =>
            {
                callbackResult = res;
                ioFail = fail;
                done = true;
            });

            SteamAPICall_t apiCall = SteamUGC.CreateItem(appId, EWorkshopFileType.k_EWorkshopFileTypeCommunity);
            callResult.Set(apiCall);

            WaitForCallbacks(() => done, CreateTimeout, "CreateItem");
            if (ioFail || callbackResult.m_eResult != EResult.k_EResultOK)
            {
                throw new InvalidOperationException($"SteamUGC.CreateItem failed (ioFailure={ioFail}, result={callbackResult.m_eResult}).");
            }

            needsLegalAgreement = callbackResult.m_bUserNeedsToAcceptWorkshopLegalAgreement;
            return callbackResult.m_nPublishedFileId.m_PublishedFileId;
        }

        private static SubmitItemUpdateResult_t SubmitUpdateAndWait(UGCUpdateHandle_t updateHandle, string changeNote)
        {
            bool done = false;
            bool ioFail = false;
            SubmitItemUpdateResult_t callbackResult = default;

            using var callResult = CallResult<SubmitItemUpdateResult_t>.Create((res, fail) =>
            {
                callbackResult = res;
                ioFail = fail;
                done = true;
            });

            SteamAPICall_t apiCall = SteamUGC.SubmitItemUpdate(updateHandle, changeNote);
            callResult.Set(apiCall);

            EItemUpdateStatus lastStatus = EItemUpdateStatus.k_EItemUpdateStatusInvalid;
            int lastPercent = -1;
            var sw = Stopwatch.StartNew();

            while (!done)
            {
                if (sw.Elapsed > SubmitTimeout)
                {
                    throw new TimeoutException($"Timed out waiting for SteamUGC.SubmitItemUpdate after {SubmitTimeout.TotalMinutes:0.#} minutes.");
                }

                SteamAPI.RunCallbacks();

                EItemUpdateStatus status = SteamUGC.GetItemUpdateProgress(updateHandle, out ulong processed, out ulong total);
                int percent = total > 0 ? (int)Math.Min(100, (processed * 100ul) / total) : -1;
                if (status != EItemUpdateStatus.k_EItemUpdateStatusInvalid
                    && (status != lastStatus || (percent >= 0 && percent / 10 != lastPercent / 10)))
                {
                    lastStatus = status;
                    lastPercent = percent;
                    string statusLabel = status.ToString().Replace("k_EItemUpdateStatus", string.Empty);
                    if (total > 0)
                    {
                        Console.WriteLine($"  [{statusLabel}] {percent}% ({processed:N0} / {total:N0} bytes)");
                    }
                    else
                    {
                        Console.WriteLine($"  [{statusLabel}]");
                    }
                }

                if (!done)
                {
                    Thread.Sleep(100);
                }
            }

            if (ioFail)
            {
                throw new InvalidOperationException("SteamUGC.SubmitItemUpdate failed with Steam IOFailure.");
            }

            return callbackResult;
        }

        private static void WaitForCallbacks(Func<bool> isDone, TimeSpan timeout, string operation)
        {
            var sw = Stopwatch.StartNew();
            while (!isDone())
            {
                if (sw.Elapsed > timeout)
                {
                    throw new TimeoutException($"Timed out waiting for Steamworks {operation} after {timeout.TotalSeconds:0}s.");
                }

                SteamAPI.RunCallbacks();
                if (!isDone())
                {
                    Thread.Sleep(50);
                }
            }
        }
    }
}
