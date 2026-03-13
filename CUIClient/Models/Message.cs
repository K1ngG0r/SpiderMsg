using System.ComponentModel.DataAnnotations.Schema;

namespace SpiderMSG.Models;

public class Message
{
    public string Id { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    
    [ForeignKey("ChatId")]
    public Chat? Chat { get; set; }
    public string SenderId { get; set; } = string.Empty;

    public string SenderName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public DateTime Timestamp { get; set; }
    public bool IsSentByMe { get; set; }
}