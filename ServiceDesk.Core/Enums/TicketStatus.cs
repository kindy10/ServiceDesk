

namespace ServiceDesk.Core.Enums
{
    /// <summary>
    /// Represents the lifgecycle states of an IT support ticker.
    /// Valid transitions between states are enforced in the service layer.
    /// </summary>
    public enum TicketStatus
    {
        New = 0, //Newly submitted by an employee; unassigned
        Assigned = 1, //Claimed by or assigned to an IT agent
        InProgress = 2, //Agent is actively investigation or working on the issue
        PendingUser = 3, //Waiting for additional information or confirmation from the employee
        Resolved = 4, //Fix applied ; awaiting employee vertification or auto-close
        Closed = 5  //Final archived state
    }

    ///<summary>
    /// Defines the urgency of a ticket and determines which SLA policy applies.
    /// </summary>
    
    public enum TicketPriority
    {
        Low = 0, //No immediate impact on business operations; can be addressed in a few days
        Medium = 1, //Some impact on business operations; should be addressed within a day or two
        High = 2, //Significant impact on business operations; should be addressed within a few hours
        Critical = 3 //Severe impact on business operations; should be addressed immediately
    }
}
