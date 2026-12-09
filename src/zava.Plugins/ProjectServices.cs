[assembly: Vela.DI.VelaServiceRegistrar(typeof(zava.Plugins.ProjectServices))]

namespace zava.Plugins
{
    using Vela.Context;
    using Vela.DI;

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
            // The project's message texts, once the Shared project holds them (see the localization guide), with
            // `using Vela.Localization;` and the Shared namespace that declares ProjectMessages:
            // context.GetRequiredService<IMessageService>().AddSource(ProjectMessages.Source);

            // A service every plugin of the assembly resolves with ctx.GetRequiredService<IMyService>():
            // services.AddScoped<IMyService>(_ => new MyService(context.Service));
        }
    }
}
