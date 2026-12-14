// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 统一输出设备操作步骤、参数和完整异常的控制台日志。
using Newtonsoft.Json;
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace RamanSpectrometer.Api.Lib
{
    internal static class ConsoleLog
    {
        private static readonly TimeZoneInfo LogTimeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");

        /// <summary>按北京时间输出步骤及JSON参数，每条日志包含线程编号。</summary>
        internal static void Write(string step, object parameters = null)
        {
            Console.WriteLine("[{0:yyyy-MM-dd HH:mm:ss.fff}] [线程{1}] {2} 参数={3}",
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LogTimeZone),
                Thread.CurrentThread.ManagedThreadId, step,
                JsonConvert.SerializeObject(parameters));
        }

        /// <summary>输出异常类型、调用堆栈及内部异常，保留原有异常处理行为。</summary>
        internal static void Error(Exception exception, [CallerMemberName] string operation = "")
        {
            Write(operation + " 异常", new { Exception = exception.ToString() });
        }
    }
}
