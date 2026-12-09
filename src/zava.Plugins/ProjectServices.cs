[assembly: Vela.DI.VelaServiceRegistrar(typeof(zava.Plugins.ProjectServices))]

namespace zava.Plugins
{
    using Vela.Context;
    using Vela.DI;
    using Vela.Localization;
    using zava.Plugins.Services;
    using zava.Shared;

    /// <summary>
    /// The services shared by the whole assembly. The services and message sources registered here apply to every
    /// plugin and Custom API of this assembly, before each one's own <c>ConfigureServices</c> (which can still
    /// override them). Keep it stateless: the sandbox shares one instance across executions.
    /// </summary>
    public sealed class ProjectServices : IServiceRegistrar
    {
        /// <inheritdoc />
        public void Register(SimpleServiceResolver services, ILocalPluginContext context)
        {
            context.GetRequiredService<IMessageService>().AddSource(ProjectMessages.Source);

            // Role membership is read as SYSTEM (ADR 0001): a user may not be allowed to read roles or teams.
            services.AddScoped<IUserRoleCheck>(_ => new UserRoleCheck(context.SystemService));
        }
    }
}
