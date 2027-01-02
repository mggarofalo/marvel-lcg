using Marvel.Observability;
using Marvel.Protocol;
using Marvel.Server;
namespace Marvel.Desktop;

/// <summary>Shares one durable embedded authority across connections for the lifetime of the desktop process.</summary>
internal sealed class DesktopPersistentHosts : IDisposable
{
    private readonly Dictionary<string, IEngineEndpoint> endpoints = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<IDisposable> lifetimes = [];

    internal IEngineEndpoint Get(
        string dataRoot, OperationalLog log, string? saveDirectory = null, string? contentDirectory = null)
    {
        string root = DesktopSaveDirectory.Resolve(saveDirectory);
        string content = DesktopContentDirectory.Resolve(contentDirectory);
        string key = root + "\0" + Path.GetFullPath(dataRoot) + "\0" + content;
        if (endpoints.TryGetValue(key, out var existing)) return existing;
        IDurableGameFactory factory = DatasetGameFactory.Load(dataRoot, content);
        try
        {
            var sessions = new FileSessionStore(Path.Combine(root, "Sessions"));
            IEngineEndpoint endpoint;
            if (factory is ICampaignGameFactory campaign)
            {
                var store = new FileCampaignStore(Path.Combine(root, "Campaigns"));
                try { endpoint = new CampaignHost(campaign, store, sessions, log: log); }
                catch { store.Dispose(); throw; }
                lifetimes.Add(store);
            }
            else endpoint = new EngineHost(factory, store: sessions, log: log);
            endpoints.Add(key, endpoint);
            return endpoint;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new DesktopStorageException(error);
        }
    }

    public void Dispose()
    {
        foreach (var lifetime in lifetimes) lifetime.Dispose();
        lifetimes.Clear();
        endpoints.Clear();
    }
}
