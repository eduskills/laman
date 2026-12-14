// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 09:26:05
// @Description : CCD采集就绪与完成等待、超时恢复。
using JYCCDLib;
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
            var timer = Stopwatch.StartNew();
            while (true)
            {
                bool ready = device.ReadyForAcquisition;
                if (timer.Elapsed >= TimeSpan.FromSeconds(5))
                    throw new TimeoutException("ReadyForAcquisition等待超时（5秒），未启动采集。");
                if (ready)
                    return;
                Thread.Sleep(50);
            }
        }

        /// <summary>根据毫秒曝光时间计算采集完成的等待上限。</summary>
        internal static TimeSpan GetCompletionTimeout(JYMCDClass device)
        {
            return TimeSpan.FromMilliseconds(device.IntegrationTime).Add(TimeSpan.FromSeconds(5));
        }

        /// <summary>等待采集结束，超过曝光时间加5秒则报错。</summary>
        internal static async Task WaitUntilCompleteAsync(JYMCDClass device, TimeSpan timeout)
        {
            var timer = Stopwatch.StartNew();
            while (!IsComplete(device, timer, timeout))
            {
                await Task.Delay(50);
            }
        }

        /// <summary>检查采集完成状态，并在等待超过上限时抛出超时错误。</summary>
        internal static bool IsComplete(JYMCDClass device, Stopwatch timer, TimeSpan timeout)
        {
            bool busy = device.AcquisitionBusy();
            if (timer != null && timer.Elapsed >= timeout)
                throw new TimeoutException("AcquisitionBusy等待超时（曝光时间+5秒），已退出本次采集。");
            return !busy;
        }

        /// <summary>超时后停止已启动的采集并强制初始化，保留原始错误和恢复结果。</summary>
        internal static TimeoutException Recover(JYMCDClass device, TimeoutException timeout,
            bool acquisitionStarted, Action forceInitialize)
        {
            var errors = new List<Exception> { timeout };
            string message = timeout.Message;
            if (acquisitionStarted)
            {
                try
                {
                    device.StopAcquisition();
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                    message += " 停止采集失败：" + ex.Message;
                }
            }
            try
            {
                forceInitialize();
                message += " 已强制初始化，请重新设置采集参数。";
            }
            catch (Exception ex)
            {
                errors.Add(ex);
                message += " 强制初始化失败：" + ex.Message;
            }
            return new TimeoutException(message, new AggregateException(errors));
        }
    }
}
