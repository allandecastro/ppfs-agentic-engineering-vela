namespace zava.Plugins.Services
{
    using System;
    using Microsoft.Xrm.Sdk;
    using Microsoft.Xrm.Sdk.Query;
    using Vela.Querying;
    using zava.Shared.Models.Generated;

    /// <summary>
    /// Tells whether a user holds a system security role, directly or through a team they belong to, in any business
    /// unit. Shared definition of "the user holds role X" (used by ACC-001).
    /// </summary>
    public interface IUserRoleCheck
    {
        /// <summary>Whether the user holds the system role whose role template id is given.</summary>
        /// <param name="userId">The user to check.</param>
        /// <param name="roleTemplateId">The role's template id (<c>Roles.XTemplateId</c>), the same on every business-unit copy and in every org.</param>
        bool HoldsSystemRole(Guid userId, Guid roleTemplateId);
    }

    /// <summary>
    /// <inheritdoc cref="IUserRoleCheck"/> Reads <c>role</c>, <c>systemuserroles</c>, <c>teamroles</c> and
    /// <c>teammembership</c> with the SYSTEM service it is given (ADR 0001): the result is a yes/no, never role data.
    /// </summary>
    public sealed class UserRoleCheck(IOrganizationService systemService) : IUserRoleCheck
    {
        private readonly IOrganizationService _systemService = systemService;

        /// <inheritdoc />
        public bool HoldsSystemRole(Guid userId, Guid roleTemplateId)
        {
            // systemuserroles / teamroles point at the business unit's copy of the role; every copy keeps the template id.
            QueryExpression direct = Query.For<Role>()
                .Select(r => r.RoleId)
                .Where(r => r.RoleTemplateId, ConditionOperator.Equal, roleTemplateId)
                .Link<SystemUserRoles>(r => r.RoleId, ur => ur.RoleId, JoinOperator.Inner, "userrole",
                    ur => ur.Where(x => x.SystemUserId, ConditionOperator.Equal, userId))
                .Top(1);
            if (_systemService.RetrieveMultiple(direct).Entities.Count > 0)
            {
                return true;
            }

            QueryExpression throughTeam = Query.For<Role>()
                .Select(r => r.RoleId)
                .Where(r => r.RoleTemplateId, ConditionOperator.Equal, roleTemplateId)
                .Link<TeamRoles>(r => r.RoleId, tr => tr.RoleId, JoinOperator.Inner, "teamrole",
                    tr => tr.Link<TeamMembership>(x => x.TeamId, tm => tm.TeamId, JoinOperator.Inner, "membership",
                        tm => tm.Where(x => x.SystemUserId, ConditionOperator.Equal, userId)))
                .Top(1);
            return _systemService.RetrieveMultiple(throughTeam).Entities.Count > 0;
        }
    }
}
