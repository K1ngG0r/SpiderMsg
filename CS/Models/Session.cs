using System;

namespace Shared;

public class Session
{
    public string Key { get; set; } = string.Empty; // Primary Key
    
    public Guid AccountId { get; set; } = Guid.NewGuid();
    
    public Account Account { get; set; } = null!;
}