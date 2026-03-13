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
    
    public string PasswordHash { get; set; } = string.Empty;

    public ICollection<Session>? Sessions { get; set; } = new List<Session>();

    [NotMapped]
    public bool isAcceptLoad { get; set; } = false;

    //Конструкторы
    public Account() { }
    public Account(string key, string userName)
    {
        UserName = userName;
    }

}
