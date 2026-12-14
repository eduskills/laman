using JYSYSTEMLIBLib;
using System.ComponentModel.DataAnnotations;

namespace RemanSpectrometer.Api.Models
{
    /// <summary>
    /// CCD测试参数模型
    /// </summary>
    public class CCDParameters
    {
        /// <summary>
        /// 曝光时间（毫秒）
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "曝光时间必须大于0")]
        public double IntegrationTime { get; set; } = 100;

        /// <summary>
        ///  gain
        /// </summary>
        public GainParameters Gain { get; set; }

        /// <summary>
        /// ADC
        /// </summary>
        public ADCParameters ADC { get; set; }

        /// <summary>
        /// CCD采集模式
        /// </summary>
        public jyCCDDataType Mode { get; set; }

        /// <summary>
        /// X轴起始点
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "XStart must be > 0")]
        public int XStart { get; set; } = 1;

        /// <summary>
        /// Y轴起始点
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "YStart must be > 0")]
        public int YStart { get; set; } = 1;

        /// <summary>
        /// X轴结束点
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "XEnd must be > 0")]
        public int XEnd { get; set; } = 1024;

        /// <summary>
        /// Y轴结束点
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "YEnd must be > 0")]
        public int YEnd { get; set; } = 1;

        /// <summary>
        /// X方向Binning
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "X方向Binning必须大于0")]
        public int XBin { get; set; } = 1;

        /// <summary>
        /// Y方向Binning
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Y方向Binning必须大于0")]
        public int YBin { get; set; } = 1;

        /// <summary>
        /// 是否打开快门
        /// </summary>
        //public bool OpenShutter { get; set; } = true;
    }

    /// <summary>
    /// 增益参数类
    /// </summary>
    public class GainParameters
    {
        /// <summary>
        /// 增益标识符
        /// </summary>
        public int Token { get; set; } = -1;

        /// <summary>
        /// 增益名称
        /// </summary>
        public string Name { private get; set; } = "NONE";
    }

    /// <summary>
    /// 模数转换器参数类
    /// </summary>
    public class ADCParameters
    {
        /// <summary>
        /// 模数转换器标识符
        /// </summary>
        public int Token { get; set; } = -1;

        /// <summary>
        /// 模数转换器名称
        /// </summary>
        public string Name { private get; set; } = "NONE";
    }
}