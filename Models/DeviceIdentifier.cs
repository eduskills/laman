namespace RamanSpectrometer.Api.Models
{
    /// <summary>
    /// 设备标识符，表示具有名称和唯一标识符的设备
    /// </summary>
    public class DeviceIdentifier
    {
        /// <summary>
        /// 设备名称
        /// </summary>
        public string Name { get; set; }
        
        /// <summary>
        /// 设备唯一标识符
        /// </summary>
        public string Id { get; set; }
    }
}
