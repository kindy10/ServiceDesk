using System;
using System.Collections.Generic;
using System.Text;

namespace ServiceDesk.Core.Constants
{
    /// <summary>
    /// Holds the names of our authorization policies so controllers can protect pages
    /// whithout typing raw strings by hand.
    /// </summary>
   public static class AppPolicies
    {
        //Only Admins can access admin pages (Categories, SLA Policies, Users)
        public const string AdminOnly = "AdminOnly";

        //Both IT Agents and Admins can access the Dashboard and Ticket Queue
        public const string AgentOrAdmin = "AgentOrAdmin";

        // Any signed-in user (Employee, Agent, or Admin) can access basic ticket features
        public const string AuthenticatedUser = "AuthenticatedUser";

    }
}
