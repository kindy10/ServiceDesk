using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;
namespace ServiceDesk.Infrastructure.Identity
{

    /// <summary>
    /// Extends ASP.NET Core IdentityUser with corporate profile fields.
    /// Lives in Infrastructure to keep ServiceDesk.Core independent of Identity packages.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;


        //Allows admins to deactivate departing employees without  deleting their ticket history
        public bool IsActive { get; set; } = true;
    }
}
