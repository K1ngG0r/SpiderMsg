using Terminal.Gui;
using SpiderMSG.Services;
using SpiderMSG.Windows;

namespace SpiderMSG;

class Program
{
    static void Main(string[] args)
    {
        Application.Init();
        try
        {
            var black = new ColorScheme
            {
                Normal = new Terminal.Gui.Attribute(Color.White, Color.Black),
                Focus = new Terminal.Gui.Attribute(Color.Black, Color.White),
                HotNormal = new Terminal.Gui.Attribute(Color.White, Color.Black),
                HotFocus = new Terminal.Gui.Attribute(Color.Black, Color.White),
                Disabled = new Terminal.Gui.Attribute(Color.Gray, Color.Black)
            };
            Colors.ColorSchemes["Base"] = black;
            Colors.ColorSchemes["TopLevel"] = black;
            Colors.ColorSchemes["Dialog"] = black;

            var csIp = args.Length > 0 ? args[0] : "127.0.0.1";
            var csPort = args.Length > 1 ? int.Parse(args[1]) : 7000;
            var vsIp = args.Length > 2 ? args[2] : "127.0.0.1";
            var vsPort = args.Length > 3 ? int.Parse(args[3]) : 8000;
            
            var publicKey = LoadOrCreatePublicKey();
            var userId = "Kinggor"; // TODO: получить из сессии

            var client = new SpiderUdpClient(csIp, csPort, vsIp, vsPort, publicKey);
            var session = new SessionStorage();
            var localStorage = new LocalStorage();
            
            var window = new MainWindow(client, session, localStorage, publicKey, userId);
            Application.Top.Add(window);
            Application.Run();
            
            window.Dispose();
            client.Dispose();
        }
        finally
        {
            Application.Shutdown();
        }
    }

    private static string LoadOrCreatePublicKey()
    {
        var keyPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SpiderMSG",
            "public.key"
        );
        
        if (File.Exists(keyPath))
            return File.ReadAllText(keyPath).Trim();
        
        var key = "SPIDERMSG_KEY_" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Path.GetDirectoryName(keyPath)!);
        File.WriteAllText(keyPath, key);
        return key;
    }
}