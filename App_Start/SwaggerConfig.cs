using System.Web.Http;
using WebActivatorEx;
using Swashbuckle.Application;
using System.IO;
using System;
using RemanSpectrometer.Api;

[assembly: PreApplicationStartMethod(typeof(SwaggerConfig), "Register")]

namespace RemanSpectrometer.Api
{
    /// <summary>
    /// Swagger Configuration
    /// </summary>
    public class SwaggerConfig
    {
        /// <summary>
        /// Registers the Swagger generator and UI.
        /// </summary>
        public static void Register()
        {
            GlobalConfiguration.Configuration
                .EnableSwagger(c =>
                    {
                        c.SingleApiVersion("v1", "RamanSpectrometer.Api");
                        var apiXml = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RamanSpectrometer.Api.xml");
                        if (File.Exists(apiXml))
                        {
                           c.IncludeXmlComments(apiXml);
                        }
                    })
                .EnableSwaggerUi(c =>
                    {
                    });
        }
    }
}