namespace SpiderMSG.Models;

public class Chat
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public DateTime LastActivity { get; set; } = DateTime.Now;
    public List<string> Participants { get; set; } = new();
    public List<Message> Messages { get; set; } = new();
}