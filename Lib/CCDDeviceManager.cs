using RemanSpectrometer.Api.Lib;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RamanSpectrometer.Api.Lib
{
    public class CCDDeviceManager
    {
        private static Thread staThread;
        private static ConcurrentQueue<DeviceOperation> operationQueue = new ConcurrentQueue<DeviceOperation>();
        private static AutoResetEvent operationEvent = new AutoResetEvent(false);
        private static volatile bool isRunning = false;
        private static CCDDevice ccdDevice;
        private static ManualResetEvent initCompleted = new ManualResetEvent(false);
        private static DeviceConnectionState connectionState = DeviceConnectionState.Disconnected;
        private static CancellationTokenSource cancellationTokenSource;

        private class DeviceOperation
        {
            public Func<object> Operation { get; set; }
            public TaskCompletionSource<object> TaskSource { get; set; }
            public string OperationName { get; set; }
            public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30); // 默认30秒超时
        }

        public enum DeviceConnectionState
        {
            Disconnected,
            Connected,
            Initialized,
            Measuring,
            Error
        }

        public static void StartManager()
        {
            if (isRunning) return;

            isRunning = true;
            cancellationTokenSource = new CancellationTokenSource();

            staThread = new Thread(STAThreadWorker)
            {
                IsBackground = true, // 改为后台线程，允许程序正常退出
                Name = "CCDSTAThread"
            };
            staThread.SetApartmentState(ApartmentState.STA);
            staThread.Start();

            // 等待线程启动，但设置超时
            if (!initCompleted.WaitOne(5000))
            {
                throw new TimeoutException("Failed to start CCD Device Manager within timeout");
            }
        }

        private static void STAThreadWorker()
        {
            Application.EnableVisualStyles();
            
            // Create a hidden form to ensure proper message loop
            using (var hiddenForm = new Form())
            {
                hiddenForm.Visible = false;
                hiddenForm.Load += (sender, e) =>
                {
                    Console.WriteLine("CCD Device Manager started on STA thread");
                    initCompleted.Set();
                };

                try
                {
                    var token = cancellationTokenSource.Token;

                    // Start a background task to process operations
                    Task.Run(async () =>
                    {
                        while (isRunning && !token.IsCancellationRequested)
                        {
                            try
                            {
                                while (operationQueue.TryDequeue(out DeviceOperation operation))
                                {
                                    ExecuteOperationWithTimeout(operation, token);
                                }

                                // Non-blocking wait
                                await Task.Delay(50, token);
                            }
                            catch (OperationCanceledException)
                            {
                                // Expected when cancellation is requested
                                break;
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error processing operations: {ex.Message}");
                            }
                        }
                    }, token);

                    // Run the message loop
                    Application.Run(hiddenForm);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"CCD STA Worker Error: {ex.Message}");
                }
                finally
                {
                    CleanupDevice();
                    Console.WriteLine("STA thread exiting");
                }
            }
        }

        private static void ExecuteOperationWithTimeout(DeviceOperation operation, CancellationToken cancellationToken)
        {
            var operationTask = Task.Run(() =>
            {
                try
                {
                    Console.WriteLine($"Executing operation: {operation.OperationName}");
                    var result = operation.Operation();
                    operation.TaskSource.SetResult(result);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Operation {operation.OperationName} failed: {ex.Message}");
                    operation.TaskSource.SetException(ex);
                }
            }, cancellationToken);

            // 等待操作完成或超时
            if (!operationTask.Wait(operation.Timeout))
            {
                Console.WriteLine($"Operation {operation.OperationName} timed out");
                operation.TaskSource.SetException(new TimeoutException($"Operation {operation.OperationName} timed out"));
            }
        }

        public static async Task<T> ExecuteOperationAsync<T>(Func<T> operation, string operationName = "Unknown", TimeSpan? timeout = null)
        {
            if (!isRunning)
                throw new InvalidOperationException("CCD Device Manager is not running");

            var taskSource = new TaskCompletionSource<object>();
            var deviceOp = new DeviceOperation
            {
                Operation = () => operation(),
                TaskSource = taskSource,
                OperationName = operationName,
                Timeout = timeout ?? TimeSpan.FromSeconds(30)
            };

            operationQueue.Enqueue(deviceOp);
            // Operation event is no longer needed with the new implementation

            try
            {
                // 添加额外的超时保护
                var timeoutTask = Task.Delay(deviceOp.Timeout.Add(TimeSpan.FromSeconds(5)));
                var completedTask = await Task.WhenAny(taskSource.Task, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    throw new TimeoutException($"Operation {operationName} exceeded total timeout");
                }

                return (T)await taskSource.Task;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Operation {operationName} error: {ex.Message}");
                throw;
            }
        }

        public static async Task ExecuteOperationAsync(Action operation, string operationName = "Unknown", TimeSpan? timeout = null)
        {
            await ExecuteOperationAsync<object>(() => { operation(); return null; }, operationName, timeout);
        }

        // 其他方法保持不变...

        public static void Shutdown()
        {
            Console.WriteLine("Shutting down CCD Device Manager...");

            try
            {
                isRunning = false;
                cancellationTokenSource?.Cancel();

                // 强制停止所有待处理的操作
                while (operationQueue.TryDequeue(out var operation))
                {
                    operation.TaskSource.SetCanceled();
                }

                operationEvent.Set();

                // 等待STA线程结束，设置超时
                if (staThread != null && staThread.IsAlive)
                {
                    if (!staThread.Join(3000)) // 3秒超时
                    {
                        Console.WriteLine("Force aborting STA thread...");
                        staThread.Abort(); // 强制终止线程（注意：这在.NET Core中不可用）
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during shutdown: {ex.Message}");
            }
            finally
            {
                cancellationTokenSource?.Dispose();
                Console.WriteLine("CCD Device Manager shutdown completed");
            }
        }

        internal static void SetConnectionState(DeviceConnectionState state)
        {
            connectionState = state;
        }

        internal static DeviceConnectionState GetConnectionState()
        {
            return connectionState;
        }

        internal static void SetDevice(CCDDevice device)
        {
            ccdDevice = device;
        }

        internal static CCDDevice GetDevice()
        {
            return ccdDevice;
        }

        private static void CleanupDevice()
        {
            try
            {
                if (ccdDevice != null)
                {
                    Console.WriteLine("Cleaning up CCD device...");

                    // 如果设备正在测量，先停止
                    if (connectionState == DeviceConnectionState.Measuring)
                    {
                        // 调用停止测量的方法
                        // ccdDevice.StopAcquisition();
                    }

                    // 断开设备连接
                    // ccdDevice.Disconnect();

                    ccdDevice = null;
                    connectionState = DeviceConnectionState.Disconnected;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during device cleanup: {ex.Message}");
            }
        }
    }
}
