// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 配置Web API路由、控制台日志、跨域及Swagger文档。
using Owin;
using RamanSpectrometer.Api.Lib;
using Swashbuckle.Application;
using System;
using System.IO;
using System.Net.Http.Formatting;
using System.Threading;
using System.Web.Http;
 using System.Web.Http.Cors;

namespace RemanSpectrometer.Api
{
    /// <summary>
    /// OWIN Startup Class
    /// </summary>
    public class Startup
    {
        public static Thread messageLoopThread { get; set; }
        public static bool isRunning { get; private set; }

        /// <summary>
        /// 配置API服务、请求日志和接口文档。
        /// </summary>
        /// <param name="appBuilder">The application builder.</param>
        public void Configuration(IAppBuilder appBuilder)
        {
            HttpConfiguration config = new HttpConfiguration();
            config.MessageHandlers.Add(new ConsoleLogHandler());
            config.Filters.Add(new ConsoleLogFilter());
            
            config.EnableCors(new EnableCorsAttribute("*", "*", "*"));
            
            config.MapHttpAttributeRoutes();
            config.Routes.MapHttpRoute(name: "DefaultApi",
                routeTemplate: "api/{controller}/{action}",
                defaults: new { id = RouteParameter.Optional }
            );
            config
                .EnableSwagger(c =>
                {
                    c.SingleApiVersion("v1", "RamanSpectrometer.Api");
                    var apiXml = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RamanSpectrometer.Api.xml");
                    c.IncludeXmlComments(apiXml);
                    // c.OperationFilter<AddFileUploadParams>();
                })
                .EnableSwaggerUi();

            //清除xml格式，使用json格式
            config.Formatters.XmlFormatter.SupportedMediaTypes.Clear();
            config.Formatters.Add(new JsonMediaTypeFormatter());

            appBuilder.UseWebApi(config);

            //CCDDeviceManager.StartManager();
        }
    }
}
