namespace zava.Plugins.Tests.Account.Plugins
{
    using System;
    using Microsoft.Xrm.Sdk;
    using Vela.Plugin;
    using zava.Shared.Models.Generated;

    /// <summary>
    /// Test-only plugin for ACC-001/C13 and C14: when a contact is created, it creates an account with a credit limit of
    /// 60,000 through another identity, as integration code does - on behalf of the user named in the contact's
    /// description (<c>user:&lt;id&gt;</c>), or as SYSTEM (<c>system</c>).
    /// </summary>
    public sealed partial class CreditLimitWriterPlugin(string unsecureConfig, string secureConfig)
        : EntityPluginBase<Contact>(unsecureConfig, secureConfig)
    {
        /// <inheritdoc />
        protected override void RegisterPluginSteps()
        {
            RegisterStep().OnCreate().PostOperation().Sync()
                .FilterOn(c => c.Description)
                .Handle(OnContactCreated);
        }

        private void OnContactCreated(OnContactCreatedContext ctx)
        {
            string how = ctx.Request.Target.Description;
            IOrganizationService service = how == "system"
                ? ctx.SystemService
                : ctx.AsUser(Guid.Parse(how.Substring("user:".Length)));
            service.Create(new Account { Name = "Written by integration", CreditLimit = new Money(60000m) });
        }
    }
}
