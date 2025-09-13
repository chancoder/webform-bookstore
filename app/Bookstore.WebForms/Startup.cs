using Bookstore.WebForms;
using Microsoft.AspNetCore.Owin;


[assembly: OwinStartup(typeof(Startup))]

namespace Bookstore.WebForms
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            // Configure dependency injection
            DependencyInjectionSetup.ConfigureDependencyInjection(app);
            
            // Configure authentication
            AuthenticationSetup.ConfigureAuthentication(app);
        }
    }
}