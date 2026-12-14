using System.Web.Http.Description;
using Swashbuckle.Swagger;

namespace RemanSpectrometer.Api
{
    /// <summary>
    /// Swagger UI 文件上传参数过滤器
    /// </summary>
    public class AddFileUploadParams : IOperationFilter
    {
        /// <summary>
        /// 应用过滤器
        /// </summary>
        /// <param name="operation">Swagger 操作</param>
        /// <param name="schemaRegistry">Swagger 架构注册表</param>
        /// <param name="apiDescription">API 描述</param>
        public void Apply(Operation operation, SchemaRegistry schemaRegistry, ApiDescription apiDescription)
        {
            if (operation.parameters != null)
            {
                operation.parameters.Add(new Parameter
                {
                    name = "file",
                    @in = "formData",
                    description = "Upload File",
                    required = false,
                    type = "file"
                });
            }
        }
    }
}
