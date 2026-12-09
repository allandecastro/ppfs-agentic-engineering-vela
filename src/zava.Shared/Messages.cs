namespace zava.Shared
{
    using Vela.Localization;

    /// <summary>The keys and texts of the messages the project's plugins show to users (English and French).</summary>
    public static class ProjectMessages
    {
        /// <summary>ACC-001: a credit limit above 50,000 needs a sales manager.</summary>
        public const string CreditLimitRequiresSalesManager = "ACC001_CREDIT_LIMIT_REQUIRES_SALES_MANAGER";

        /// <summary>The source of every message of the project, registered once by each plugin assembly.</summary>
        public static readonly IMessageSource Source = new DictionaryMessageSource()
            .Add(1033, CreditLimitRequiresSalesManager,
                "Only a sales manager can grant a credit limit above 50,000. Ask a sales manager to set this credit limit.")
            .Add(1036, CreditLimitRequiresSalesManager,
                "Seul un responsable des ventes peut accorder une limite de crédit supérieure à 50 000. Demandez à un responsable des ventes de saisir cette limite.");
    }
}
