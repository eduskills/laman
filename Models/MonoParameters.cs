using JYSYSTEMLIBLib;

namespace RamanSpectrometer.Api.Models
{
    /// <summary>
    /// 单色仪参数模型
    /// </summary>
    public class MonoParameters
    {
        /// <summary>
        /// 目标波长值(nm)
        /// </summary>
        public double? Wavelength { get; set; }

        /// <summary>
        /// 光栅索引
        /// </summary>
        public int? GratingTurret { get; set; }

        /// <summary>
        /// 狭缝设置
        /// </summary>
        public SlitParameters Slit { get; set; }

        /// <summary>
        /// 反射镜设置
        /// </summary>
        public MirrorParameters Mirror { get; set; }
    }

    /// <summary>
    /// 狭缝参数
    /// </summary>
    public class SlitParameters
    {
        /// <summary>
        /// 狭缝位置
        /// </summary>
        public SlitLocation Location { get; set; }

        /// <summary>
        /// 目标宽度
        /// </summary>
        public double Width { get; set; }
    }

    /// <summary>
    /// 反射镜参数
    /// </summary>
    public class MirrorParameters
    {
        /// <summary>
        /// 反射镜 (Entrance or Exit)
        /// </summary>
        public MirrorLocation Mirror { get; set; }

        /// <summary>
        /// 目标位置 (Front or Side)
        /// </summary>
        public MirrorLocation Position { get; set; }
    }
}