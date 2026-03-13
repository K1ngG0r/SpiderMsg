
using System.Net;

namespace Server;

internal class Program
{
    static async Task Main(string[] args)
    {
        try{
            var CancellationToken = new CancellationToken();

            var server = new UdpServer(IPAddress.Any ,8000);
            await server.StartAsync(CancellationToken);

            Console.ReadLine();
            await server.StopAsync();
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }
}
