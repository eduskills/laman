// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 记录API原始入参、绑定参数、返回结果及未处理异常。
using RamanSpectrometer.Api.Lib;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace RemanSpectrometer.Api
{
    internal sealed class ConsoleLogHandler : DelegatingHandler
    {
        internal const string RequestIdKey = "ConsoleLog.RequestId";

        /// <summary>在模型绑定前缓冲并记录原始请求体，随后按原流程分发请求。</summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var requestId = Guid.NewGuid().ToString("N");
            request.Properties[RequestIdKey] = requestId;
            var body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
            ConsoleLog.Write("API 收到请求", new
            {
                RequestId = requestId,
                Method = request.Method.Method,
                Url = request.RequestUri.ToString(),
                Body = body
            });
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                ConsoleLog.Write("API HTTP响应", new { RequestId = requestId, StatusCode = (int)response.StatusCode });
                return response;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex, "API " + requestId);
                throw;
            }
        }
    }

    internal sealed class ConsoleLogFilter : ActionFilterAttribute
    {
        /// <summary>在执行接口前记录包含默认值的绑定参数及模型校验状态。</summary>
        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            var request = actionContext.Request;
            object requestId;
            request.Properties.TryGetValue(ConsoleLogHandler.RequestIdKey, out requestId);
            ConsoleLog.Write("API 参数绑定完成", new
            {
                RequestId = requestId,
                Method = request.Method.Method,
                Url = request.RequestUri.ToString(),
                Arguments = actionContext.ActionArguments,
                ModelStateValid = actionContext.ModelState.IsValid
            });
        }

        /// <summary>记录接口结果及HTTP状态，采集数组仅记录元素数，异常输出完整堆栈。</summary>
        public override void OnActionExecuted(HttpActionExecutedContext actionExecutedContext)
        {
            var request = actionExecutedContext.Request;
            object requestId;
            request.Properties.TryGetValue(ConsoleLogHandler.RequestIdKey, out requestId);
            if (actionExecutedContext.Exception != null)
                ConsoleLog.Error(actionExecutedContext.Exception, "API " + requestId);

            var response = actionExecutedContext.Response;
            var content = response == null ? null : response.Content as ObjectContent;
            object result = content == null ? null : content.Value;
            var array = result as Array;
            if (array != null)
                result = new { ElementCount = array.Length, Rank = array.Rank };
            ConsoleLog.Write("API 请求结束", new
            {
                RequestId = requestId,
                Url = request.RequestUri.ToString(),
                StatusCode = response == null ? (int?)null : (int)response.StatusCode,
                Result = result
            });
        }
    }
}
