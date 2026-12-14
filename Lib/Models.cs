using RemanSpectrometer.Api.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RamanSpectrometer.Api.Lib
{
    // 连接结果
    public class DeviceConnectionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    // 初始化结果
    public class DeviceInitializeResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    // 设备状态
    public class DeviceStatusResult
    {
        public bool IsConnected { get; set; }
        public bool IsInitialized { get; set; }
        public string AcquisitionStatus { get; set; }
    }

    // 参数查询结果
    public class DeviceParametersResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        
        public CCDParameters Parameters { get; set; }
    }

    // 操作结果
    public class DeviceOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    // 测量结果
    public class MeasurementResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    // 测量数据结果
    public class MeasurementDataResult
    {
        public bool Success { get; set; }
        public double[] Data { get; set; }
        public int DataLength { get; set; }
        public DateTime Timestamp { get; set; }
        public string Message { get; set; }
    }

}
