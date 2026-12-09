namespace zava.Plugins.Tests.Account.Plugins
{
    using System;
    using System.Linq;
    using Microsoft.Xrm.Sdk;
    using Vela.Constants;
    using Vela.Context;
    using Vela.Testing;
    using Vela.Testing.Security;
    using Xunit;
    using zava.Plugins.Account.Plugins;
    using zava.Shared.Models.Generated;

    /// <summary>
    /// Tests of <see cref="AccountPlugin"/> for rule ACC-001 (a credit limit above 50,000 is granted by a sales manager
    /// only), on <see cref="PluginPipeline"/> with the org's real Sales Manager and Salesperson roles.
    /// </summary>
    public sealed class AccountPluginTests
    {
        private const string EnglishRefusal =
            "Only a sales manager can grant a credit limit above 50,000. Ask a sales manager to set this credit limit.";

        private const string FrenchRefusal =
            "Seul un responsable des ventes peut accorder une limite de crédit supérieure à 50 000. Demandez à un responsable des ventes de saisir cette limite.";

        private static readonly Guid RootBu = new Guid("10000000-0000-0000-0000-000000000001");
        private static readonly Guid ChildBu = new Guid("10000000-0000-0000-0000-000000000002");
        private static readonly Guid Seller = new Guid("20000000-0000-0000-0000-000000000001");
        private static readonly Guid Manager = new Guid("20000000-0000-0000-0000-000000000002");
        private static readonly Guid TeamManager = new Guid("20000000-0000-0000-0000-000000000003");
        private static readonly Guid ChildBuManager = new Guid("20000000-0000-0000-0000-000000000004");
        private static readonly Guid ManagerWithoutRoleRead = new Guid("20000000-0000-0000-0000-000000000005");
        private static readonly Guid ManagersTeam = new Guid("30000000-0000-0000-0000-000000000001");
        private static readonly Guid SellersTeamWithManagerRole = new Guid("30000000-0000-0000-0000-000000000002");
        private static readonly Guid SellersTeam = new Guid("30000000-0000-0000-0000-000000000003");
        private static readonly Guid RestrictedSalesManagerRoleId = new Guid("40000000-0000-0000-0000-000000000001");
        private const string RestrictedSalesManagerName = "Sales Manager without Read on role and team";

        [Fact]
        [Trait("Case", "ACC-001/C1")]
        public void C1_Refuses_A_Create_Above_50000_By_A_User_Without_Sales_Manager()
        {
            PluginPipeline pipeline = Pipeline(Seller);

            InvalidPluginExecutionException error = Assert.ThrowsAny<InvalidPluginExecutionException>(() =>
                pipeline.Service.Create(NewAccount(60000m)));

            Assert.Equal(EnglishRefusal, error.Message);
            Assert.Empty(pipeline.GetAll(Account.EntityLogicalNameValue));
        }

        [Fact]
        [Trait("Case", "ACC-001/C2")]
        public void C2_Creates_An_Account_Above_50000_For_A_Direct_Sales_Manager()
        {
            PluginPipeline pipeline = Pipeline(Manager);

            Guid id = pipeline.Service.Create(NewAccount(60000m));

            Assert.True(Assert.Single(pipeline.ExecutionLog).HandlerInvoked);
            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C3")]
        public void C3_Creates_An_Account_At_Exactly_50000_For_A_User_Without_Sales_Manager()
        {
            PluginPipeline pipeline = Pipeline(Seller);

            Guid id = pipeline.Service.Create(NewAccount(50000m));

            PipelineExecutionEntry run = Assert.Single(pipeline.ExecutionLog);
            Assert.True(run.HandlerInvoked);
            Assert.Equal("Create", run.Message);
            Assert.Equal(PluginStages.PreOperation, run.Stage);
            Assert.Equal(50000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C4")]
        public void C4_Refuses_A_Raise_From_40000_To_60000_By_A_User_Without_Sales_Manager()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller).Seed(ExistingAccount(id, 40000m));

            InvalidPluginExecutionException error = Assert.ThrowsAny<InvalidPluginExecutionException>(() =>
                pipeline.Service.Update(new Account { Id = id, CreditLimit = new Money(60000m) }));

            Assert.Equal(EnglishRefusal, error.Message);
            Assert.Equal(40000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C5")]
        public void C5_Saves_A_Raise_By_A_User_Holding_Sales_Manager_Through_A_Team()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(TeamManager).Seed(ExistingAccount(id, 40000m));

            pipeline.Service.Update(new Account { Id = id, CreditLimit = new Money(60000m) });

            Assert.True(Assert.Single(pipeline.ExecutionLog).HandlerInvoked);
            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C6")]
        public void C6_Creates_An_Account_Above_50000_For_A_Sales_Manager_In_A_Child_Business_Unit()
        {
            PluginPipeline pipeline = Pipeline(ChildBuManager, ChildBu);

            Guid id = pipeline.Service.Create(NewAccount(60000m));

            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C7")]
        public void C7_Saves_A_Lowering_From_80000_To_60000_By_A_User_Without_Sales_Manager()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller).Seed(ExistingAccount(id, 80000m));

            pipeline.Service.Update(new Account { Id = id, CreditLimit = new Money(60000m) });

            Assert.True(Assert.Single(pipeline.ExecutionLog).HandlerInvoked);
            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C8")]
        public void C8_Saves_An_Unchanged_60000_Sent_Again_By_A_User_Without_Sales_Manager()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller).Seed(ExistingAccount(id, 60000m));

            pipeline.Service.Update(new Account { Id = id, CreditLimit = new Money(60000m) });

            PipelineExecutionEntry run = Assert.Single(pipeline.ExecutionLog);
            Assert.True(run.HandlerInvoked);
            Assert.Equal("Update", run.Message);
            Assert.Equal(PluginStages.PreOperation, run.Stage);
            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C9")]
        public void C9_Refuses_A_Raise_From_60000_To_70000_By_A_User_Without_Sales_Manager()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller).Seed(ExistingAccount(id, 60000m));

            InvalidPluginExecutionException error = Assert.ThrowsAny<InvalidPluginExecutionException>(() =>
                pipeline.Service.Update(new Account { Id = id, CreditLimit = new Money(70000m) }));

            Assert.Equal(EnglishRefusal, error.Message);
            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C10")]
        public void C10_Saves_A_Cleared_Credit_Limit_By_A_User_Without_Sales_Manager()
        {
            Guid id = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller).Seed(ExistingAccount(id, 80000m));

            pipeline.Service.Update(new Account { Id = id, CreditLimit = null });

            Assert.True(Assert.Single(pipeline.ExecutionLog).HandlerInvoked);
            Assert.Null(SavedCreditLimit(pipeline, id));
        }

        [Fact]
        [Trait("Case", "ACC-001/C11")]
        public void C11_Refuses_In_French_For_A_User_Whose_UI_Language_Is_French()
        {
            PluginPipeline pipeline = Pipeline(Seller)
                .Seed(new Entity("usersettings", Guid.NewGuid()) { ["systemuserid"] = Seller, ["uilanguageid"] = 1036 });

            InvalidPluginExecutionException error = Assert.ThrowsAny<InvalidPluginExecutionException>(() =>
                pipeline.Service.Create(NewAccount(60000m)));

            Assert.Equal(FrenchRefusal, error.Message);
        }

        [Fact]
        [Trait("Case", "ACC-001/C12")]
        public void C12_Compares_The_Amount_As_Entered_Whatever_The_Currency()
        {
            Guid eur = Guid.NewGuid();
            PluginPipeline pipeline = Pipeline(Seller)
                .Seed(new Entity("transactioncurrency", eur) { ["isocurrencycode"] = "EUR", ["exchangerate"] = 0.9m });
            Account account = NewAccount(48000m);
            account.TransactionCurrencyId = new EntityReference("transactioncurrency", eur);

            Guid id = pipeline.Service.Create(account);

            Account saved = pipeline.GetAll(Account.EntityLogicalNameValue).Single(e => e.Id == id).ToEntity<Account>();
            Assert.Equal(48000m, saved.CreditLimit.Value);
            Assert.True(saved.CreditLimit_Base.Value > 50000m);
            Assert.True(Assert.Single(pipeline.ExecutionLog, e => e.PluginTypeName == typeof(AccountPlugin).FullName).HandlerInvoked);
        }

        [Fact]
        [Trait("Case", "ACC-001/C13")]
        public void C13_Checks_The_User_The_Operation_Runs_As_When_It_Impersonates_A_Sales_Manager()
        {
            PluginPipeline pipeline = Pipeline(Seller).Register<CreditLimitWriterPlugin>();

            pipeline.Service.Create(new Contact { LastName = "Driver", Description = "user:" + Manager });

            Account saved = Assert.Single(pipeline.GetAll(Account.EntityLogicalNameValue)).ToEntity<Account>();
            Assert.Equal(60000m, saved.CreditLimit.Value);
        }

        [Fact]
        [Trait("Case", "ACC-001/C14")]
        public void C14_Refuses_A_Write_Above_50000_Made_As_System()
        {
            PluginPipeline pipeline = Pipeline(Manager).Register<CreditLimitWriterPlugin>();

            InvalidPluginExecutionException error = Assert.ThrowsAny<InvalidPluginExecutionException>(() =>
                pipeline.Service.Create(new Contact { LastName = "Driver", Description = "system" }));

            Assert.Equal(EnglishRefusal, error.Message);
            Assert.Empty(pipeline.GetAll(Account.EntityLogicalNameValue));
        }

        [Fact]
        [Trait("Case", "ACC-001/C15")]
        public void C15_Creates_For_A_Sales_Manager_Whose_Roles_Cannot_Read_Roles_Or_Teams()
        {
            PluginPipeline pipeline = Pipeline(ManagerWithoutRoleRead);

            Guid id = pipeline.Service.Create(NewAccount(60000m));

            Assert.Equal(60000m, SavedCreditLimit(pipeline, id));
        }

        // Every pipeline declares the same principals, so each query of the role check also meets rows it must not match:
        // another user's Sales Manager role, a team holding Sales Manager that the seller is not a member of, and a team
        // the seller is a member of that holds another role (Salesperson).
        private static PluginPipeline Pipeline(Guid currentUser, Guid? businessUnit = null)
        {
            (string Entity, string Level, string Privilege)[] withoutRoleAndTeamRead = Roles.SalesManager
                .Where(g => !(g.Privilege == "Read" && (g.Entity == "role" || g.Entity == "team")))
                .ToArray();

            return PluginPipeline.Empty()
                .WithCurrentUser(currentUser)
                .WithCurrentBusinessUnit(businessUnit ?? RootBu)
                .WithSecurity(s => s
                    .BusinessUnit(RootBu, Guid.Empty)
                    .BusinessUnit(ChildBu, RootBu)
                    .Role(Roles.SalespersonName, Roles.SalespersonId, Roles.SalespersonTemplateId, Roles.Salesperson)
                    .Role(Roles.SalesManagerName, Roles.SalesManagerId, Roles.SalesManagerTemplateId, Roles.SalesManager)
                    .Role(RestrictedSalesManagerName, RestrictedSalesManagerRoleId, Roles.SalesManagerTemplateId, withoutRoleAndTeamRead)
                    .Team(ManagersTeam, RootBu, Roles.SalesManagerName)
                    .Team(SellersTeamWithManagerRole, RootBu, Roles.SalesManagerName)
                    .Team(SellersTeam, RootBu, Roles.SalespersonName)
                    .User(Manager, RootBu, Roles.SalesManagerName)
                    .User(Seller, RootBu, Roles.SalespersonName)
                    .User(TeamManager, RootBu, Roles.SalespersonName)
                    .User(ChildBuManager, ChildBu, Roles.SalesManagerName)
                    .User(ManagerWithoutRoleRead, RootBu, RestrictedSalesManagerName)
                    .Member(TeamManager, SellersTeamWithManagerRole)
                    .Member(Seller, SellersTeam))
                .Register<AccountPlugin>();
        }

        private static Account NewAccount(decimal creditLimit) =>
            new Account { Name = "Zava", CreditLimit = new Money(creditLimit) };

        private static Account ExistingAccount(Guid id, decimal creditLimit) =>
            new Account
            {
                Id = id,
                Name = "Zava",
                CreditLimit = new Money(creditLimit),
                OwnerId = new EntityReference("systemuser", Seller),
                OwningBusinessUnit = new EntityReference("businessunit", RootBu),
            };

        private static decimal? SavedCreditLimit(PluginPipeline pipeline, Guid id) =>
            pipeline.GetAll(Account.EntityLogicalNameValue).Single(e => e.Id == id).ToEntity<Account>().CreditLimit?.Value;
    }
}
