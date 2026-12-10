using System;
using System.Collections.Generic;
using System.Text;

namespace ServiceDesk.Core.Constants
{
    /// <summary>
    /// Holds the exact role names used across the whole app so we never mistype them as plain text.
    /// </summary>
    public  static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Agent = "Agent";
        public const string Employee = "Employee";

        //Useful helper when seeding all roles in a loop
        public static readonly string[] All = [Admin, Agent, Employee];
    }
}
