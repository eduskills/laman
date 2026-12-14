// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : CCD采集等待、超时恢复及各阶段控制台日志。
using JYCCDLib;
using RamanSpectrometer.Api.Lib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace RemanSpectrometer.Api.Lib
{
    internal static class CCDAcquisition
    {
        /// <summary>等待CCD就绪，超过5秒则终止等待。</summary>
        internal static void WaitUntilReady(JYMCDClass device)
        {
            ConsoleLog.Write("CCD 等待ReadyForAcquisition开始", new { TimeoutMilliseconds = 5000 });
            var timer = Stopwatch.StartNew();
            while (true)
            {
                bool ready = device.ReadyForAcquisition;
                if (timer.Elapsed >= TimeSpan.FromSeconds(5))
                {
                    ConsoleLog.Write("CCD 等待ReadyForAcquisition超时", new { ready, timer.ElapsedMilliseconds });
                    throw new TimeoutException("ReadyForAcquisition等待超时（5秒），未启动采集。");
                }
                if (ready)
                {
                    ConsoleLog.Write("CCD 等待ReadyForAcquisition完成", new { ready, timer.ElapsedMilliseconds });
                    return;
                }
                Thread.Sleep(50);
            }
        }

        /// <summary>根据毫秒曝光时间计算采集完成的等待上限。</summary>
        internal static TimeSpan GetCompletionTimeout(JYMCDClass device)
        {
            var integrationTime = device.IntegrationTime;
            var timeout = TimeSpan.FromMilliseconds(integrationTime).Add(TimeSpan.FromSeconds(5));
            ConsoleLog.Write("CCD 计算采集超时", new { IntegrationTimeMilliseconds = integrationTime, TimeoutMilliseconds = timeout.TotalMilliseconds });
            return timeout;
        }

        /// <summary>等待采集结束，超过曝光时间加5秒则报错。</summary>
        internal static async Task WaitUntilCompleteAsync(JYMCDClass device, TimeSpan timeout)
        {
            ConsoleLog.Write("CCD 等待AcquisitionBusy结束开始", new { TimeoutMilliseconds = timeout.TotalMilliseconds });
            var timer = Stopwatch.StartNew();
            while (!IsComplete(device, timer, timeout))
            {
                await Task.Delay(50);
            }
            ConsoleLog.Write("CCD 等待AcquisitionBusy结束完成", new { timer.ElapsedMilliseconds });
        }

        /// <summary>检查采集完成状态，并在等待超过上限时抛出超时错误。</summary>
        internal static bool IsComplete(JYMCDClass device, Stopwatch timer, TimeSpan timeout)
        {
            bool busy = device.AcquisitionBusy();
            if (timer != null && timer.Elapsed >= timeout)
            {
                ConsoleLog.Write("CCD 等待AcquisitionBusy结束超时", new { busy, timer.ElapsedMilliseconds, TimeoutMilliseconds = timeout.TotalMilliseconds });
                throw new TimeoutException("AcquisitionBusy等待超时（曝光时间+5秒），已退出本次采集。");
            }
            return !busy;
        }

        /// <summary>超时后停止已启动的采集并强制初始化，保留原始错误和恢复结果。</summary>
        internal static TimeoutException Recover(JYMCDClass device, TimeoutException timeout,
            bool acquisitionStarted, Action forceInitialize)
        {
            ConsoleLog.Error(timeout);
            ConsoleLog.Write("CCD 超时恢复开始", new { acquisitionStarted });
            var errors = new List<Exception> { timeout };
            string message = timeout.Message;
            if (acquisitionStarted)
            {
                try
                {
                    ConsoleLog.Write("CCD 超时恢复停止采集开始");
                    device.StopAcquisition();
                    ConsoleLog.Write("CCD 超时恢复停止采集完成");
                }
                catch (Exception ex)
                {
                    ConsoleLog.Error(ex);
                    errors.Add(ex);
                    message += " 停止采集失败：" + ex.Message;
                }
            }
            try
            {
                ConsoleLog.Write("CCD 超时恢复强制初始化开始");
                forceInitialize();
                ConsoleLog.Write("CCD 超时恢复强制初始化完成");
                message += " 已强制初始化，请重新设置采集参数。";
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                errors.Add(ex);
                message += " 强制初始化失败：" + ex.Message;
            }
            ConsoleLog.Write("CCD 超时恢复结束", new { Message = message, RecoveryErrorCount = errors.Count - 1 });
            return new TimeoutException(message, new AggregateException(errors));
        }
    }
}
