using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Shared;

public class Message
{
    [Key]
    public Guid Id {get; set;} = Guid.NewGuid();

    public Guid ChatId {get; set; } = Guid.NewGuid();

    [JsonIgnore]
    public Account Sender {get; set;}
    public required Guid SenderId{get; set;}

    [NotMapped]
    public required PublicAccount PublicSender {get; set;}

    public byte[] Content {get; set;} = new byte[0];
}