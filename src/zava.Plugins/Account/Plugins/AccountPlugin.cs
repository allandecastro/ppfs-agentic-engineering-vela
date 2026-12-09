namespace zava.Plugins.Account.Plugins
{
    using Vela.Context;
    using Vela.Plugin;
    using zava.Plugins.Services;
    using zava.Shared;
    using zava.Shared.Models.Generated;

    /// <summary>
    /// The steps on the account table. ACC-001: a credit limit above 50,000 is granted by a sales manager only.
    /// </summary>
    public sealed partial class AccountPlugin(string unsecureConfig, string secureConfig) : EntityPluginBase<Account>(unsecureConfig, secureConfig)
    {
        private const decimal CreditLimitNeedingSalesManager = 50000m;

        /// <inheritdoc />
        protected override void RegisterPluginSteps()
        {
            RegisterStep().OnCreate()
                .PreOperation()
                .Sync()
                .FilterOn(e => e.CreditLimit)
                .WithDescription("ACC-001: a credit limit above 50,000 needs a sales manager.")
                .Handle(OnCreditLimitGranting);

            RegisterStep().OnUpdate()
                .PreOperation()
                .Sync()
                .FilterOn(e => e.CreditLimit)
                .WithPreImage(e => e.CreditLimit)
                .WithDescription("ACC-001: raising a credit limit above 50,000 needs a sales manager.")
                .Handle(OnCreditLimitRaising);
        }

        // ACC-001 C1-C3, C6, C11-C15: Sync PreOperation, so a refusal rolls the create back.
        private void OnCreditLimitGranting(OnCreditLimitGrantingContext ctx) =>
            EnsureSalesManagerGrants(ctx, ctx.Request.Target.CreditLimit?.Value, previous: null);

        // ACC-001 C4, C5, C7-C10: PreOperation, so the pre-image is read in the transaction it is compared against.
        private void OnCreditLimitRaising(OnCreditLimitRaisingContext ctx) =>
            EnsureSalesManagerGrants(ctx, ctx.Request.Target.CreditLimit?.Value, ctx.PreImage.CreditLimit?.Value);

        // Only a raise above the threshold needs the role: an unchanged, lowered or cleared value is always allowed.
        private static void EnsureSalesManagerGrants(ILocalPluginContext ctx, decimal? requested, decimal? previous)
        {
            if (requested is not decimal value || value <= CreditLimitNeedingSalesManager || value <= previous)
            {
                return;
            }

            // The user the operation runs as (the impersonated one, SYSTEM for a SYSTEM write), by decision ACC-001/C13-C14.
            if (!ctx.GetRequiredService<IUserRoleCheck>().HoldsSystemRole(ctx.UserId, Roles.SalesManagerTemplateId))
            {
                throw ctx.BusinessError(ProjectMessages.CreditLimitRequiresSalesManager);
            }
        }
    }
}
