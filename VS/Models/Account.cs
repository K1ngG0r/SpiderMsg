using System.Net;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace Shared;

public class Account
{
    [Key]
    public Guid Id {get; set;} = Guid.NewGuid();
    
    [Required]
    [MaxLength(100)]
    public string UserName { get; set; } = string.Empty;

    public byte[] ProfilePicture {get; set; } = new byte[32];
    public string Description {get; set; } = string.Empty;
    public string PublicKey {get; set; } = string.Empty;

    public ICollection<Session>? Sessions { get; set; } = new List<Session>();

    public List<Message>? UnreadUpdates { get; set; } = new List<Message>();

    public ICollection<ChatMember>? ChatMemberships { get; set; } = new List<ChatMember>();    

    //Конструктор
    public Account() { }

}


public sealed record PublicAccount(
    string UserName,
    byte[] ProfilePicture,
    string Description,
    string PublicKey
);
