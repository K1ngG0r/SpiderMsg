using System.Text.Json;

namespace SpiderMSG.Services;

public class SessionStorage
{
    private readonly string _path;

    public SessionStorage()
    {
        _path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SpiderMSG",
            "session.dat"
        );
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
    }

    public void Save(string publicKey, string? csSession, string? vsSession)
    {
        var data = new { PublicKey = publicKey, CsSession = csSession, VsSession = vsSession };
        File.WriteAllText(_path, JsonSerializer.Serialize(data));
    }

    public (string PublicKey, string? CsSession, string? VsSession) Load()
    {
        if (!File.Exists(_path)) return (string.Empty, null, null);
        var json = File.ReadAllText(_path);
        var data = JsonSerializer.Deserialize<SessionData>(json);
        return (data?.PublicKey ?? string.Empty, data?.CsSession, data?.VsSession);
    }

    public void Clear()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    private record SessionData(string PublicKey, string? CsSession, string? VsSession);
}