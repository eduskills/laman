using JYCONFIGBROWSERCOMPONENTLib;
using RamanSpectrometer.Api.Models;
using System.Collections.Generic;

namespace RamanSpectrometer.Api.Lib
{
    /// <summary>
    /// 设备管理器，用于管理和获取可用的设备
    /// </summary>
    public class DeviceManager
    {
        /// <summary>
        /// 设备浏览器接口
        /// </summary>
        private JYConfigBrowerInterface _jyBrowser;

        /// <summary>
        /// 加载设备浏览器
        /// </summary>
        public void Load()
        {
            if (_jyBrowser == null)
            {
                _jyBrowser = new JYConfigBrowerInterface();
                _jyBrowser.Load();
            }
        }

        /// <summary>
        /// 获取可用的单色仪设备列表
        /// </summary>
        /// <returns>单色仪设备列表</returns>
        public List<DeviceIdentifier> GetAvailableMonos()
        {
            var monos = new List<DeviceIdentifier>();
            string name, id;
            id = _jyBrowser.GetFirstMono(out name);
            while (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
            {
                monos.Add(new DeviceIdentifier { Name = name, Id = id });
                id = _jyBrowser.GetNextMono(out name);
            }
            return monos;
        }

        /// <summary>
        /// 获取可用的CCD设备列表
        /// </summary>
        /// <returns>CCD设备列表</returns>
        public List<DeviceIdentifier> GetAvailableCCDs()
        {
            var ccds = new List<DeviceIdentifier>();
            string name, id;
            id = _jyBrowser.GetFirstCCD(out name);
            while (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
            {
                ccds.Add(new DeviceIdentifier { Name = name, Id = id });
                id = _jyBrowser.GetNextCCD(out name);
            }
            return ccds;
        }
    }
}
