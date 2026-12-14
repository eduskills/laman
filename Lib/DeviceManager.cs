// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 加载设备配置、枚举可用设备并记录控制台日志。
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
            ConsoleLog.Write("设备浏览器加载开始", new { AlreadyLoaded = _jyBrowser != null });
            if (_jyBrowser == null)
            {
                _jyBrowser = new JYConfigBrowerInterface();
                _jyBrowser.Load();
            }
            ConsoleLog.Write("设备浏览器加载完成");
        }

        /// <summary>
        /// 获取可用的单色仪设备列表
        /// </summary>
        /// <returns>单色仪设备列表</returns>
        public List<DeviceIdentifier> GetAvailableMonos()
        {
            ConsoleLog.Write("枚举单色仪开始");
            var monos = new List<DeviceIdentifier>();
            string name, id;
            id = _jyBrowser.GetFirstMono(out name);
            while (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
            {
                monos.Add(new DeviceIdentifier { Name = name, Id = id });
                ConsoleLog.Write("发现单色仪", new { id, name });
                id = _jyBrowser.GetNextMono(out name);
            }
            ConsoleLog.Write("枚举单色仪完成", new { Count = monos.Count });
            return monos;
        }

        /// <summary>
        /// 获取可用的CCD设备列表
        /// </summary>
        /// <returns>CCD设备列表</returns>
        public List<DeviceIdentifier> GetAvailableCCDs()
        {
            ConsoleLog.Write("枚举CCD开始");
            var ccds = new List<DeviceIdentifier>();
            string name, id;
            id = _jyBrowser.GetFirstCCD(out name);
            while (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
            {
                ccds.Add(new DeviceIdentifier { Name = name, Id = id });
                ConsoleLog.Write("发现CCD", new { id, name });
                id = _jyBrowser.GetNextCCD(out name);
            }
            ConsoleLog.Write("枚举CCD完成", new { Count = ccds.Count });
            return ccds;
        }
    }
}
