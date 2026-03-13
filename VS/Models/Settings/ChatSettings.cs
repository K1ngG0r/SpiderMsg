using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Shared;


public class ChatSettings
{
    [JsonIgnore]
    [Key]
    public Guid Id{get; set; } = new Guid();
    public string Name {get; set;} = string.Empty;
    public string Description {get; set;} = string.Empty;
    public byte[] Picture {get; set;} = new byte[0];

    [JsonIgnore]
    public List<Chat> ChatsWithSettings {get; set; } = new List<Chat>();

    public ChatSettings() { } 
    public ChatSettings(
    string name,
    string description,
    byte[] picture)
    {
        Name = name;
        Description = description;
        Picture = picture;  
    }
}