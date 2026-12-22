using System.Reflection;
using System.Text.Json;
using System.Xml.Serialization;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MediaTaggingManager;
using Jellyfin.Plugin.MediaTaggingManager.Api;
using Jellyfin.Plugin.MediaTaggingManager.Configuration;
using Jellyfin.Plugin.MediaTaggingManager.Models;
using Jellyfin.Plugin.MediaTaggingManager.ScheduledTasks;
using Jellyfin.Plugin.MediaTaggingManager.Services;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

// No credentials or real libraries: exercise the plugin against the target server assemblies.
var root = Path.Combine(Path.GetTempPath(), "mtm-compatibility-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
    checks++;
}

try
{
    var paths = Stub.Create<IApplicationPaths>((method, _) => method.Name switch
    {
        "get_PluginsPath" => Path.Combine(root, "plugins"),
        "get_PluginConfigurationsPath" => Path.Combine(root, "config"),
        _ => throw new NotSupportedException(method.Name)
    });
    var serializer = new TestXmlSerializer();
    var plugin = new Plugin(paths, serializer);
    var data = plugin.DataFolderPath;
    Check(plugin.Id == Guid.Parse("c7b639bd-55c5-4694-aa8e-32c816048da8"), "existing plugin identity");
    Check(plugin.ConfigurationFileName == "Jellyfin.Plugin.MediaTaggingManager.xml", "existing configuration filename");

    // Populate every persisted setting so a clone cannot silently lose an unrelated field.
    var config = new PluginConfiguration();
    foreach (var property in typeof(PluginConfiguration).GetProperties().Where(p => p.CanWrite))
    {
        var type = property.PropertyType;
        object? value = type == typeof(bool) ? true
            : type == typeof(int) ? 24
            : type == typeof(string) ? "fixture-" + property.Name
            : type == typeof(string[]) ? new[] { "fixture-one", "fixture-two" }
            : type == typeof(Guid[]) ? new[] { Guid.NewGuid() }
            : type == typeof(DateTime?) ? new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)
            : null;
        if (value is not null) property.SetValue(config, value);
    }
    config.UnknownTagMappings = [new() { Kind = "Provider", Name = "Original", OfficialName = "Canonical" }];
    Directory.CreateDirectory(Path.GetDirectoryName(plugin.ConfigurationFilePath)!);
    serializer.SerializeToFile(config, plugin.ConfigurationFilePath);
    var xml = File.ReadAllText(plugin.ConfigurationFilePath);
    File.WriteAllText(plugin.ConfigurationFilePath, xml.Replace("</PluginConfiguration>", "<RetiredSetting>ignored</RetiredSetting></PluginConfiguration>"));
    plugin = new Plugin(paths, serializer);
    Check(JsonSerializer.Serialize(plugin.Configuration) == JsonSerializer.Serialize(config), "old XML settings load without resets, including retired XML elements");
    var before = JsonSerializer.Serialize(plugin.Configuration);
    plugin.SaveCurrentConfiguration();
    Check(JsonSerializer.Serialize(plugin.Configuration) == before, "all settings survive the configuration clone and save");
    plugin = new Plugin(paths, serializer);
    Check(JsonSerializer.Serialize(plugin.Configuration) == before && plugin.DataFolderPath == data, "configuration and data location survive plugin restart");

    var libraryId = Guid.NewGuid();
    var item = new Movie { Id = Guid.NewGuid(), Name = "Fixture movie", Tags = ["Provider: External", "Personal"], Genres = ["NFO genre"] };
    var queries = new List<InternalItemsQuery>();
    var people = new List<PersonInfo>();
    var writes = 0;
    var library = Stub.Create<ILibraryManager>((method, args) => method.Name switch
    {
        "GetItemList" => Query((InternalItemsQuery)args[0]!),
        "GetItemById" => (Guid)args[0]! == item.Id ? item : null,
        "GetCollectionFolders" => new List<Folder> { new CollectionFolder { Id = libraryId, Name = "Selected virtual library" } },
        "GetPeople" => people.ToArray(),
        "UpdatePeopleAsync" => WritePeople(args),
        "UpdateItemAsync" => Write(args),
        "GetVirtualFolders" => new List<VirtualFolderInfo>(),
        _ => throw new NotSupportedException(method.Name)
    });
    IReadOnlyList<BaseItem> Query(InternalItemsQuery query)
    {
        queries.Add(query);
        return query.ParentId == libraryId ? new BaseItem[] { item } : [];
    }
    Task Write(object?[] args)
    {
        Check(ReferenceEquals(args[0], item) && (ItemUpdateType)args[2]! == ItemUpdateType.MetadataEdit,
            "writes use Jellyfin's metadata-edit pipeline");
        writes++;
        return Task.CompletedTask;
    }
    Task WritePeople(object?[] args)
    {
        people = ((IReadOnlyList<PersonInfo>)args[1]!).ToList();
        return Task.CompletedTask;
    }

    IReadOnlyList<IScheduledTaskWorker> activeWorkers = [];
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddSingleton(library);
    services.AddSingleton(Stub.Create<IProviderManager>((m, _) => throw new NotSupportedException(m.Name)));
    services.AddSingleton(Stub.Create<ITaskManager>((m, _) => m.Name == "get_ScheduledTasks" ? activeWorkers : throw new NotSupportedException(m.Name)));
    new ServiceRegistrator().RegisterServices(services, null!);
    using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    var controller = ActivatorUtilities.CreateInstance<ProviderNetworkController>(provider);
    Check(controller.GetSettings() is OkObjectResult, "Jellyfin 12 dependency injection resolves all controller services");
    var page = plugin.GetPages().Single();
    Check(page.Name == "Media Tagging Manager" && page.EnableInMainMenu
        && typeof(Plugin).Assembly.GetManifestResourceStream(page.EmbeddedResourcePath) is not null,
        "same dashboard entry and embedded page");
    Check(typeof(ProviderNetworkController).GetCustomAttribute<AuthorizeAttribute>()?.Policy == "RequiresElevation",
        "dashboard API remains administrator-only");

    var tasks = provider.GetServices<IScheduledTask>().ToArray();
    string[] taskKeys = ["MediaTaggingManagerRefresh", "MediaTaggingManagerManualScan", "MediaTaggingManagerCastCrewPhotos", "MediaTaggingManagerMoreLikeThis", "MediaTaggingManagerProduction", "MediaTaggingManagerRatings", "MediaTaggingManagerLanguages"];
    Check(tasks.Select(t => t.Key).Order().SequenceEqual(taskKeys.Order()), "all seven task keys remain compatible with Collection Manager's activity gate");
#if COLLECTION_MANAGER_CONTRACT
    var gate = new Jellyfin.Plugin.CollectionManager.Services.MediaTaggingManagerActivityGate(provider.GetRequiredService<ITaskManager>());
    var workerState = TaskState.Running;
    activeWorkers = [Stub.Create<IScheduledTaskWorker>((method, _) => method.Name switch
    {
        "get_ScheduledTask" => tasks[0],
        "get_State" => workerState,
        _ => throw new NotSupportedException(method.Name)
    })];
    Check(gate.IsBusy, "current Collection Manager gate defers while tagging runs");
    workerState = TaskState.Cancelling;
    Check(gate.IsBusy, "current Collection Manager gate also waits for cancellation");
    workerState = TaskState.Idle;
    Check(!gate.IsBusy, "current Collection Manager gate resumes after tagging finishes");
    activeWorkers = [];
#endif
    Check(provider.GetServices<ILibraryPostScanTask>().Single() is NewMediaPostScanTask, "new-media post-scan hook resolves");
    plugin.UpdateConfiguration(c => { c.EnableAutomaticRefresh = false; c.LibraryIds = [libraryId]; c.EnableLogoCaching = true; c.LogoCacheLimitMegabytes = 10; });
    var refresh = tasks.OfType<RefreshAvailabilityTask>().Single();
    Check(!refresh.GetDefaultTriggers().Any(), "disabled schedules stay disabled");
    plugin.UpdateConfiguration(c => { c.EnableAutomaticRefresh = true; c.RefreshIntervalHours = 24; });
    Check(refresh.GetDefaultTriggers().Single().IntervalTicks == TimeSpan.FromHours(24).Ticks, "existing scheduled interval semantics");

    var scanner = provider.GetRequiredService<ProviderNetworkScanner>();
    var dashboard = scanner.GetDashboardItems(null, null, null, null).Single();
    Check(dashboard.NativeGenres.Contains("NFO genre") && item.Genres.SequenceEqual(new[] { "NFO genre" }), "native NFO genres remain visible and unchanged");
    Check(queries.All(q => q.ParentId == libraryId && q.Recursive && q.IncludeItemTypes.Contains(BaseItemKind.Movie) && q.IncludeItemTypes.Contains(BaseItemKind.Series)), "dashboard queries remain recursive and scoped to selected movie/series libraries");
    var queryCount = queries.Count;
    plugin.UpdateConfiguration(c => c.LibraryIds = []);
    Check(!scanner.GetDashboardItems(null, null, null, null).Any() && queries.Count == queryCount, "empty library selection never queries all libraries");
    plugin.UpdateConfiguration(c => c.LibraryIds = [libraryId]);
    Check(SelectedLibraryScope.FindLibraryId(library, item, [libraryId]) == libraryId,
        "virtual library membership does not depend on a physical top-parent ID");
    Check(SelectedLibraryScope.FindLibraryId(library, item, [Guid.NewGuid()]) is null
        && SelectedLibraryScope.FindLibraryId(library, item, []) is null,
        "unselected and empty library scopes reject the item");

    var ownership = provider.GetRequiredService<TagOwnershipStore>();
    await ownership.RecordAsync([new() { ItemId = item.Id, LibraryId = libraryId, Tag = "Provider: Owned" }], CancellationToken.None);
    var reopenedOwnership = new TagOwnershipStore();
    Check((await reopenedOwnership.GetForItemAsync(item.Id, CancellationToken.None)).Single().Tag == "Provider: Owned", "ownership JSON remains readable after restart");
    Check(!(await reopenedOwnership.GetForItemAsync(item.Id, CancellationToken.None)).Any(v => v.Tag == "Provider: External"), "pre-existing tags never acquire inferred ownership");

    var backups = provider.GetRequiredService<TagBackupManager>();
    var backup = await backups.CreateAsync("Fixture backup", [libraryId], CancellationToken.None);
    item.Tags = ["Provider: Owned", "Changed"];
    await backups.RestoreAsync(backup.Id, null, CancellationToken.None);
    Check(item.Tags.SequenceEqual(new[] { "Provider: External", "Personal" }) && writes == 1, "backup restore preserves complete original tag list");
    Check(!(await ownership.GetForItemAsync(item.Id, CancellationToken.None)).Any(), "backup restore clears stale ownership claims");
    var restored = item.Tags.ToArray();
    using (var cancelled = new CancellationTokenSource())
    {
        cancelled.Cancel();
        try
        {
            await backups.CreateAsync("Cancelled", [libraryId], cancelled.Token);
            throw new InvalidOperationException("Expected cancellation");
        }
        catch (OperationCanceledException) { }
    }
    Check(item.Tags.SequenceEqual(restored) && writes == 1, "cancelled backup does not write media metadata");

    // Use actual scanner/services with a deterministic provider; no external API calls.
    ((MediaBrowser.Common.Plugins.BasePlugin<PluginConfiguration>)plugin).UpdateConfiguration(new PluginConfiguration
    {
        LibraryIds = [libraryId], TmdbApiKey = "fixture-token", EnableLogoCaching = true
    });
    item.ProviderIds["Tmdb"] = "42";
    item.Tags = ["Provider: External", "Provider: Owned", "Personal"];
    await ownership.RecordAsync([new() { ItemId = item.Id, LibraryId = libraryId, Tag = "Provider: Owned" }], CancellationToken.None);
    var source = new FixtureSource();
    var isolatedScanner = ActivatorUtilities.CreateInstance<ProviderNetworkScanner>(provider, (object)new IAvailabilitySource[] { source });
    var priorWrites = writes;
    source.Fail = true;
    await isolatedScanner.ScanLibraryAsync(libraryId, null, CancellationToken.None);
    Check(item.Tags.Contains("Provider: Owned") && item.Tags.Contains("Provider: External") && writes == priorWrites,
        "failed provider lookups preserve owned and external tags without metadata writes");
    source.Fail = false;
    await isolatedScanner.ScanLibraryAsync(libraryId, null, CancellationToken.None);
    Check(!item.Tags.Contains("Provider: Owned") && item.Tags.Contains("Provider: External")
        && item.Tags.Contains("Provider: New") && item.Tags.Contains("Personal") && item.Genres.Contains("NFO genre"),
        "scan replaces only owned tags and preserves NFO genres and external tags");
    priorWrites = writes;
    await isolatedScanner.ScanLibraryAsync(libraryId, null, CancellationToken.None);
    Check(writes == priorWrites, "unchanged scan does not rewrite metadata or NFOs");
    plugin.UpdateConfiguration(c => c.LibraryIds = []);
    queryCount = queries.Count;
    await isolatedScanner.ScanConfiguredLibrariesAsync(null, CancellationToken.None);
    Check(queries.Count == queryCount && writes == priorWrites, "empty selection scans perform no library reads or writes");
    plugin.UpdateConfiguration(c => c.LibraryIds = [libraryId]);

    plugin.UpdateConfiguration(c => { c.TagGenres = true; c.TagKeywords = true; c.SelectedGenreNames = ["Fixture Genre"]; });
    await isolatedScanner.ApplyManualTagsAsync(item.Id, ["New"], ["Fixture Network"], ["Fixture Genre"], ["Fixture Keyword"], ["Fixture Collection"], CancellationToken.None);
    Check(item.Tags.Contains("Network: Fixture Network") && item.Tags.Contains("Genre: Fixture Genre")
        && item.Tags.Contains("Keyword: Fixture Keyword") && item.Tags.Contains("Collection: Fixture Collection"),
        "manual edit accepts a movie in its selected virtual library");
    priorWrites = writes;
    plugin.UpdateConfiguration(c => c.LibraryIds = [Guid.NewGuid()]);
    try
    {
        await isolatedScanner.ApplyManualTagsAsync(item.Id, ["Disallowed"], [], [], [], [], CancellationToken.None);
        throw new Exception("Expected unselected-library rejection");
    }
    catch (InvalidOperationException) { }
    Check(writes == priorWrites && !item.Tags.Contains("Provider: Disallowed"), "manual edit cannot write outside selected libraries");
    plugin.UpdateConfiguration(c => c.LibraryIds = [libraryId]);
    await provider.GetRequiredService<ProductionManager>().UpdateItemAsync(item.Id, ["Fixture Studio"], ["United Kingdom"], CancellationToken.None);
    Check(item.Studios.SequenceEqual(new[] { "Fixture Studio" }) && item.ProductionLocations.SequenceEqual(new[] { "United Kingdom" }),
        "production edit uses the same selected virtual-library boundary");
    item.Studios = ["Fixture Studio", "External Studio"];
    var productionOwnership = provider.GetRequiredService<ProductionOwnershipStore>();
    await productionOwnership.RecordAsync([new() { ItemId = item.Id, LibraryId = libraryId, Kind = "Company", Name = "Fixture Studio" }], CancellationToken.None);
    var production = provider.GetRequiredService<ProductionManager>();
    plugin.UpdateConfiguration(c => c.LibraryIds = []);
    Check((await production.RemoveOwnedAsync(true, false, CancellationToken.None)).CompaniesRemoved == 0,
        "production cleanup cannot edit an unselected library");
    plugin.UpdateConfiguration(c => c.LibraryIds = [libraryId]);
    Check((await production.RemoveOwnedAsync(true, false, CancellationToken.None)).CompaniesRemoved == 1
        && item.Studios.SequenceEqual(new[] { "External Studio" }), "production cleanup removes only owned values in selected virtual libraries");
    people = [new() { Name = "Owned Actor", Type = PersonKind.Actor, Role = "Fixture role" }, new() { Name = "External Actor", Type = PersonKind.Actor }];
    await provider.GetRequiredService<CastCrewOwnershipStore>().RecordAssignmentsAsync(
        [new() { ItemId = item.Id, Name = "Owned Actor", Type = PersonKind.Actor, Role = "Fixture role" }], CancellationToken.None);
    var cast = provider.GetRequiredService<CastCrewManager>();
    plugin.UpdateConfiguration(c => c.LibraryIds = []);
    Check((await cast.RemoveOwnedAssignmentsAsync(CancellationToken.None)).CastOrCrewRemoved == 0 && people.Count == 2,
        "cast cleanup cannot edit an unselected library");
    plugin.UpdateConfiguration(c => c.LibraryIds = [libraryId]);
    Check((await cast.RemoveOwnedAssignmentsAsync(CancellationToken.None)).CastOrCrewRemoved == 1
        && people.Single().Name == "External Actor", "cast cleanup removes only owned credits in selected virtual libraries");

    var logos = provider.GetRequiredService<ProviderNetworkLogoCache>();
    byte[] image = [137, 80, 78, 71, 13, 10, 26, 10];
    await logos.SaveUploadedAsync(TagKind.Provider, "Disney Plus", new MemoryStream(image), "image/png", CancellationToken.None);
    var logo = await logos.OpenAsync(TagKind.Provider, "Disney+", CancellationToken.None);
    Check(logo is not null && logo.ContentType == "image/png", "uploaded logos retain canonical name lookup");
    if (logo is not null) await logo.Stream.DisposeAsync();
    using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "provider-network-logos", "index.json")));
    var entry = index.RootElement.GetProperty("Provider:Disney+");
    Check(entry.GetProperty("ContentType").GetString() == "image/png"
        && File.Exists(Path.Combine(data, "provider-network-logos", entry.GetProperty("FileName").GetString()!)),
        "Home Screen's logo index path, key and file fields remain compatible");
    Check(typeof(Plugin).FullName == "Jellyfin.Plugin.MediaTaggingManager.Plugin"
        && ReferenceEquals(typeof(Plugin).GetProperty("Instance")!.GetValue(null), plugin), "Home Screen reflection bridge can discover the plugin");
    Check((int)TagKind.Provider == 0 && (int)TagKind.Network == 1 && (int)TagKind.Genre == 2
        && (int)TagKind.Keyword == 3 && (int)TagKind.Collection == 4 && (int)TagKind.ProductionCompany == 5,
        "Collection Manager's numeric logo-kind mapping stays compatible");
    Check(new[] { TagKind.Provider, TagKind.Network, TagKind.Genre, TagKind.Keyword, TagKind.Collection }
        .Select(k => TagNaming.Format(k, "Fixture")).SequenceEqual(new[] { "Provider: Fixture", "Network: Fixture", "Genre: Fixture", "Keyword: Fixture", "Collection: Fixture" }),
        "shared tag prefixes remain exact");
    Console.WriteLine($"{checks} compatibility checks passed against Jellyfin 12.4.0.");
}
finally
{
    Directory.Delete(root, recursive: true);
}

public class Stub : DispatchProxy
{
    public Func<MethodInfo, object?[], object?> Handler { get; set; } = null!;
    public static T Create<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var instance = Create<T, Stub>();
        ((Stub)(object)instance).Handler = handler;
        return instance;
    }
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args ?? []);
}

public sealed class TestXmlSerializer : IXmlSerializer
{
    public object DeserializeFromStream(Type type, Stream stream) => new XmlSerializer(type).Deserialize(stream)!;
    public void SerializeToStream(object obj, Stream stream) => new XmlSerializer(obj.GetType()).Serialize(stream, obj);
    public void SerializeToFile(object obj, string file) { using var stream = File.Create(file); SerializeToStream(obj, stream); }
    public object DeserializeFromFile(Type type, string file) { using var stream = File.OpenRead(file); return DeserializeFromStream(type, stream); }
    public object DeserializeFromBytes(Type type, byte[] buffer) { using var stream = new MemoryStream(buffer); return DeserializeFromStream(type, stream); }
}

public sealed class FixtureSource : IAvailabilitySource
{
    public string Name => "TMDb";
    public bool Fail { get; set; }
    public Task<SourceLookupResult> LookupAsync(ExternalIds ids, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Fail) throw new HttpRequestException("Fixture provider unavailable");
        return Task.FromResult(new SourceLookupResult(Name, [new SourceTag(TagKind.Provider, "New", Name)]));
    }
}
