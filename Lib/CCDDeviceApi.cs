// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 09:26:05
// @Description : CCD设备异步服务接口及采集结果保存。
using RamanSpectrometer.Api.Models;
using RemanSpectrometer.Api.Lib;
using RemanSpectrometer.Api.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RamanSpectrometer.Api.Lib
{
    public static class CCDDeviceAPI
    {
        /// <summary>
        /// 结果文件保存路径
        /// </summary>
        private static readonly string ResultsPath = ConfigurationManager.AppSettings["ResultsPath"] ?? @"C:\RamanResults";

        // 1. 连接设备
        /// <summary>通过设备队列连接CCD。</summary>
        public static async Task<DeviceConnectionResult> ConnectAsync(string deviceId, bool simulationMode)
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    if (CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Disconnected)
                    {
                        return new DeviceConnectionResult
                        {
                            Success = false,
                            Message = "Device is already connected",
                        };
                    }

                    var device = new CCDDevice();
                    var connected = device.Connect(deviceId, simulationMode);

                    if (connected)
                    {
                        CCDDeviceManager.SetDevice(device);
                        CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Connected);

                        return new DeviceConnectionResult
                        {
                            Success = true,
                            Message = "Device connected successfully",
                        };
                    }
                    else
                    {
                        CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Error);
                        return new DeviceConnectionResult
                        {
                            Success = false,
                            Message = "Failed to connect to device",
                        };
                    }
                }, "ConnectDevice");
            }
            catch (Exception ex)
            {
                CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Error);
                return new DeviceConnectionResult
                {
                    Success = false,
                    Message = $"Connection error: {ex.Message}",
                };
            }
        }

        // 2. 初始化设备
        /// <summary>通过设备队列初始化CCD。</summary>
        public static async Task<DeviceInitializeResult> InitializeAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var currentState = CCDDeviceManager.GetConnectionState();
                    if (currentState != CCDDeviceManager.DeviceConnectionState.Connected)
                    {
                        return new DeviceInitializeResult
                        {
                            Success = false,
                            Message = $"Device must be connected first. Current state: {currentState}",
                        };
                    }

                    var device = CCDDeviceManager.GetDevice();
                    if (device == null)
                    {
                        CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Error);
                        return new DeviceInitializeResult
                        {
                            Success = false,
                            Message = "Device not found",
                        };
                    }

                    var initialized = device.Initialize();

                    if (initialized)
                    {
                        CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Initialized);
                        return new DeviceInitializeResult
                        {
                            Success = true,
                            Message = "Device initialized successfully",
                        };
                    }
                    else
                    {
                        CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Error);
                        return new DeviceInitializeResult
                        {
                            Success = false,
                            Message = "Failed to initialize device",
                        };
                    }
                }, "InitializeDevice");
            }
            catch (Exception ex)
            {
                CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Error);
                return new DeviceInitializeResult
                {
                    Success = false,
                    Message = $"Initialization error: {ex.Message}",
                };
            }
        }
        /// <summary>读取CCD连接和采集状态。</summary>
        private static DeviceStatusResult GetStatus()
        {
            var device = CCDDeviceManager.GetDevice();
            var connectionState = CCDDeviceManager.GetConnectionState();

            var status = new DeviceStatusResult
            {
                IsConnected = connectionState != CCDDeviceManager.DeviceConnectionState.Disconnected,
                IsInitialized = connectionState == CCDDeviceManager.DeviceConnectionState.Initialized,
            };

            if (device != null && connectionState == CCDDeviceManager.DeviceConnectionState.Initialized)
            {
                // 获取设备具体状态信息
                status.AcquisitionStatus = GetAcquisitionStatus(device);
            }

            return status;
        }

        // 3. 查看设备状态
        /// <summary>异步读取CCD状态。</summary>
        public static async Task<DeviceStatusResult> GetStatusAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    return GetStatus();

                }, "GetDeviceStatus");
            }
            catch (Exception ex)
            {
                return new DeviceStatusResult
                {
                    IsConnected = false,
                    IsInitialized = false,
                };
            }
        }

        // Get Gains    
        /// <summary>异步枚举增益。</summary>
        public static async Task<List<GainParameters>> GetGainsAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
                    {
                        throw new Exception("Device not initialized");
                    }

                    // 设置参数
                    return device.GetGains();
                }, "GetGains");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error disconnecting device: {ex.Message}");
            }
        }

        // Get Gains    
        /// <summary>异步枚举ADC。</summary>
        public static async Task<List<ADCParameters>> GetADCsAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
                    {
                        throw new Exception("Device not initialized");
                    }

                    // 设置参数
                    return device.GetADCs();
                }, "GetADCs");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error disconnecting device: {ex.Message}");
            }
        }

        /// <summary>读取当前采集参数。</summary>
        public static CCDParameters GetParameters()
        {
            var device = CCDDeviceManager.GetDevice();
            if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
            {
                throw new Exception("Device not initialized");
            }

            CCDParameters parameters = new CCDParameters();
            // get Integration Time
            parameters.IntegrationTime = device.GetIntegrationTime();
            parameters.Gain = new GainParameters();
            parameters.Gain.Token = device.JYMCDClass.Gain;
            parameters.ADC = new ADCParameters();
            parameters.ADC.Token = device.JYMCDClass.CurrentADC;

            return parameters;
        }

        // 4. 查看设备参数
        /// <summary>异步读取采集参数。</summary>
        public static async Task<CCDParameters> GetParametersAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    return GetParameters();
                }, "GetDeviceParameters");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error getting parameters: {ex.Message}");
            }
        }

        // 5. 设置设备参数
        /// <summary>异步设置采集参数。</summary>
        public static async Task<DeviceOperationResult> SetParametersAsync(CCDParameters parameters)
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
                    {
                        return new DeviceOperationResult
                        {
                            Success = false,
                            Message = "Device not initialized"
                        };
                    }

                    // 设置参数
                    device.SetParameters(parameters);

                    return new DeviceOperationResult
                    {
                        Success = true,
                        Message = "Parameters set successfully"
                    };
                }, "SetDeviceParameters");
            }
            catch (Exception ex)
            {
                return new DeviceOperationResult
                {
                    Success = false,
                    Message = $"Error setting parameters: {ex.Message}"
                };
            }
        }

        // 6. 开启测量
        /// <summary>启动采集并等待完成或超时，成功后保存结果。</summary>
        public static async Task<MeasurementResult> StartMeasurementAsync(MeasurementRequest request)
        {
            // Ensure the results directory exists
            Directory.CreateDirectory(ResultsPath);
            String filePath = Path.Combine(ResultsPath, request.FileName);

            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
                    {
                        return new MeasurementResult
                        {
                            Success = false,
                            Message = "Device not initialized"
                        };
                    }

                    if (device.IsAcquisitionAndSaving)
                    {
                        return new MeasurementResult
                        {
                            Success = false,
                            Message = "Device is currently acquiring data"
                        };
                    }

                    Console.WriteLine("Starting acquisition...");
                    device.StartAcquisition(request.OpenShutter);

                    Console.WriteLine("Waiting acquisition...");
                    while (!device.IsAcquisitionComplete())
                    {
                        System.Threading.Thread.Sleep(50);
                    }

                    Console.WriteLine("Acquisition complete, processing result...");
                    var ccdResult = device.GetResult();
                    Console.WriteLine("Get first data object...");
                    var ccdData = device.GetDataObject();
                    if (ccdData == null)
                    {
                        Console.WriteLine("No data object found in the result.");
                        throw new Exception("No data object found in the result.");
                    }
                    Console.WriteLine("Saving result to file...");
                    ccdData.Save(filePath);
                    Console.WriteLine($"Saving to {filePath}");

                    return new MeasurementResult
                    {
                        Success = true,
                        Message = $"CCD Measurement success, data save to [{filePath}]",
                    };
                }, "StartMeasurement", TimeSpan.FromSeconds(600));
            }
            catch (Exception ex)
            {
                return new MeasurementResult
                {
                    Success = false,
                    Message = $"Error starting measurement: {ex.Message}"
                };
            }
        }

        // 6. 开启测量
        /// <summary>发起SDK后台采集并等待完成或超时。</summary>
        public static async Task StartMeasurementBackground(MeasurementRequest request)
        {
            var device = CCDDeviceManager.GetDevice();
            await device.StartAcquisitionBackground(request.OpenShutter);
        }

        // 获取测量数据
        /// <summary>异步读取采集结果数据。</summary>
        public static async Task<object> GetMeasurementDataAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device == null || CCDDeviceManager.GetConnectionState() != CCDDeviceManager.DeviceConnectionState.Initialized)
                    {
                        return new MeasurementDataResult
                        {
                            Success = false,
                            Message = "Device not initialized"
                        };
                    }

                    var data = GetAcquisitionData(device);

                    return data;
                }, "GetMeasurementData");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error getting measurement data: {ex.Message}");
            }
        }

        // 断开设备连接
        /// <summary>异步断开CCD连接。</summary>
        public static async Task<DeviceOperationResult> DisconnectAsync()
        {
            try
            {
                return await CCDDeviceManager.ExecuteOperationAsync(() =>
                {
                    var device = CCDDeviceManager.GetDevice();
                    if (device != null)
                    {
                        // 这里调用设备断开连接的方法
                        // device.Disconnect();
                    }

                    CCDDeviceManager.SetDevice(null);
                    CCDDeviceManager.SetConnectionState(CCDDeviceManager.DeviceConnectionState.Disconnected);

                    return new DeviceOperationResult
                    {
                        Success = true,
                        Message = "Device disconnected successfully"
                    };
                }, "DisconnectDevice");
            }
            catch (Exception ex)
            {
                return new DeviceOperationResult
                {
                    Success = false,
                    Message = $"Error disconnecting device: {ex.Message}"
                };
            }
        }

        // 辅助方法 - 这些需要根据实际的CCDDevice类实现
        /// <summary>将采集标记转换为状态文本。</summary>
        private static string GetAcquisitionStatus(CCDDevice device)
        {
            // 调用实际的获取采集状态方法
            return device.IsAcquisitionAndSaving ? "Acquiring" : "Idle"; 
        }

        /// <summary>获取支持的增益列表。</summary>
        private static List<GainParameters> GetGains()
        {
            var device = CCDDeviceManager.GetDevice();
            // 调用实际的获取增益方法
            return device.GetGains();
        }

        /// <summary>获取支持的ADC列表。</summary>
        private static List<ADCParameters> GetADCs()
        {
            var device = CCDDeviceManager.GetDevice();
            // 调用实际的获取增益方法
            return device.GetADCs();
        }

        /// <summary>预留横向合并设置入口，当前未实现。</summary>
        private static void SetBinningX(CCDDevice device, int binning)
        {
            // 调用实际的设置Binning X方法
        }

        /// <summary>预留纵向合并设置入口，当前未实现。</summary>
        private static void SetBinningY(CCDDevice device, int binning)
        {
            // 调用实际的设置Binning Y方法
        }

        /// <summary>预留目标温度设置入口，当前未实现。</summary>
        private static void SetTargetTemperature(CCDDevice device, double temperature)
        {
            // 调用实际的设置目标温度方法
        }

        /// <summary>预留累加次数设置入口，当前未实现。</summary>
        private static void SetAccumulations(CCDDevice device, int count)
        {
            // 调用实际的设置累加次数方法
        }

        /// <summary>预留启动入口，当前仅返回示例结果。</summary>
        private static bool StartAcquisition(CCDDevice device)
        {
            // 调用实际的开始采集方法
            return true; // 示例
        }

        /// <summary>读取首个数据对象中的数组。</summary>
        private static object GetAcquisitionData(CCDDevice device)
        {
            var ccdData = device.ccdResult.GetFirstDataObject();
            ccdData.GetDataAsArray(out object dataArray, true, 1);
            return dataArray;
        }
    }

}
