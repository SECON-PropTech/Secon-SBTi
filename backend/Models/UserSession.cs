using System;
using System.Collections.Generic;

namespace SeconSbtiBackend.Models;

public partial class UserSession
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateTime ExpiresAt { get; set; }

    public virtual AppUser User { get; set; } = null!;
}
