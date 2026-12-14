// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 单色仪设备控制及操作步骤、参数的控制台日志。
using System;
using System.Runtime.InteropServices;
using JYMONOLib;
using JYSYSTEMLIBLib;

namespace RamanSpectrometer.Api.Lib
{
    /// <summary>
    /// 单色仪设备类，负责单色仪设备的控制和操作
    /// </summary>
    public class MonoDevice
    {
        /// <summary>
        /// 单色仪COM组件实例
        /// </summary>
        private MonochromatorClass _mono;
        
        /// <summary>
        /// 单色仪初始化状态标志
        /// </summary>
        private bool _isInitialized = false;

        /// <summary>
        /// 获取单色仪是否已初始化
        /// </summary>
        public bool IsInitialized => _isInitialized;

        /// <summary>
        /// 初始化单色仪设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="simulationMode">是否使用模拟模式，默认为true</param>
        /// <exception cref="Exception">初始化失败时抛出异常</exception>
        public void Initialize(string deviceId, bool simulationMode = true)
        {
            ConsoleLog.Write("单色仪初始化开始", new { deviceId, simulationMode, IsInitialized });
            try
            {
                if (_mono == null)
                {
                    _mono = new MonochromatorClass();
                }

                _mono.Uniqueid = deviceId;
                ConsoleLog.Write("单色仪Load开始", new { deviceId });
                _mono.Load();
                ConsoleLog.Write("单色仪Load完成");

                if (simulationMode)
                {
                    ConsoleLog.Write("单色仪SDK Initialize开始", new { Force = false, simulationMode });
                    _mono.Initialize(false, true);
                }
                else
                {
                    ConsoleLog.Write("单色仪OpenCommunications开始");
                    _mono.OpenCommunications();
                    ConsoleLog.Write("单色仪OpenCommunications完成");
                    ConsoleLog.Write("单色仪SDK Initialize开始", new { Force = true, simulationMode });
                    _mono.Initialize(true, false);
                }

                _isInitialized = true;
                ConsoleLog.Write("单色仪初始化完成", new { IsInitialized });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                throw new Exception($"单色仪初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 设置单色仪波长
        /// </summary>
        /// <param name="wavelength">目标波长值(nm)</param>
        /// <exception cref="InvalidOperationException">单色仪未初始化时抛出异常</exception>
        public void SetWavelength(double wavelength)
        {
            ConsoleLog.Write("单色仪设置波长开始", new { wavelength, Unit = "nm", IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoWavelength(wavelength);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
            ConsoleLog.Write("单色仪设置波长完成", new { wavelength });
        }

        /// <summary>
        /// 获取单色仪当前波长
        /// </summary>
        /// <returns>当前波长值(nm)</returns>
        /// <exception cref="InvalidOperationException">单色仪未初始化时抛出异常</exception>
        public double GetCurrentWavelength()
        {
            ConsoleLog.Write("单色仪读取当前波长开始", new { IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            var wavelength = _mono.GetCurrentWavelength();
            ConsoleLog.Write("单色仪读取当前波长完成", new { wavelength });
            return wavelength;
        }

        /// <summary>
        /// 获取光栅列表
        /// </summary>
        /// <returns>光栅列表</returns>
        public object GetGratings()
        {
            ConsoleLog.Write("单色仪读取光栅列表开始", new { IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            object oGratings;
            double dCurrTurr;
            _mono.GetCurrentGrating(out dCurrTurr, out oGratings);
            ConsoleLog.Write("单色仪读取光栅列表完成", new { CurrentTurret = dCurrTurr });
            return oGratings;
        }

        /// <summary>
        /// 获取当前光栅的索引
        /// </summary>
        /// <returns>当前光栅的索引</returns>
        public int GetCurrentGratingTurret()
        {
            ConsoleLog.Write("单色仪读取当前光栅开始", new { IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            var turret = _mono.GetCurrentTurret();
            ConsoleLog.Write("单色仪读取当前光栅完成", new { turret });
            return turret;
        }

        /// <summary>
        /// 设置单色仪光栅
        /// </summary>
        /// <param name="turretIndex">光栅索引</param>
        public void SetGrating(int turretIndex)
        {
            ConsoleLog.Write("单色仪设置光栅开始", new { turretIndex, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoTurret(turretIndex);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
            ConsoleLog.Write("单色仪设置光栅完成", new { turretIndex });
        }

        /// <summary>
        /// 检查子项目是否安装
        /// </summary>
        /// <param name="item">子项目类型</param>
        /// <returns>是否安装</returns>
        public bool IsSubItemInstalled(MonoSubItemType item)
        {
            ConsoleLog.Write("单色仪检查组件开始", new { item, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            var installed = _mono.IsSubItemInstalled(item);
            ConsoleLog.Write("单色仪检查组件完成", new { item, installed });
            return installed;
        }

        /// <summary>
        /// 获取狭缝宽度
        /// </summary>
        /// <param name="location">狭缝位置</param>
        /// <returns>狭缝宽度</returns>
        public double GetCurrentSlitWidth(SlitLocation location)
        {
            ConsoleLog.Write("单色仪读取狭缝宽度开始", new { location, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            var width = _mono.GetCurrentSlitWidth(location);
            ConsoleLog.Write("单色仪读取狭缝宽度完成", new { location, width });
            return width;
        }

        /// <summary>
        /// 设置狭缝宽度
        /// </summary>
        /// <param name="location">狭缝位置</param>
        /// <param name="width">目标宽度</param>
        public void SetSlitWidth(SlitLocation location, double width)
        {
            ConsoleLog.Write("单色仪设置狭缝开始", new { location, width, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoSlitWidth(location, width);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
            ConsoleLog.Write("单色仪设置狭缝完成", new { location, width });
        }

        /// <summary>
        /// 获取反射镜位置
        /// </summary>
        /// <param name="location">反射镜位置 (Entrance or Exit)</param>
        /// <returns>当前位置 (Front or Side)</returns>
        public MirrorLocation GetCurrentMirrorPosition(MirrorLocation location)
        {
            ConsoleLog.Write("单色仪读取反射镜位置开始", new { location, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            var position = _mono.GetCurrentMirrorPosition(location);
            ConsoleLog.Write("单色仪读取反射镜位置完成", new { location, position });
            return position;
        }

        /// <summary>
        /// 设置反射镜位置
        /// </summary>
        /// <param name="mirror">反射镜 (Entrance or Exit)</param>
        /// <param name="position">目标位置 (Front or Side)</param>
        public void SetMirrorPosition(MirrorLocation mirror, MirrorLocation position)
        {
            ConsoleLog.Write("单色仪设置反射镜开始", new { mirror, position, IsInitialized });
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoMirrorPosition(mirror, position);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
            ConsoleLog.Write("单色仪设置反射镜完成", new { mirror, position });
        }

        /// <summary>
        /// 检查单色仪是否处于忙碌状态
        /// </summary>
        /// <returns>如果单色仪正在执行操作返回true，否则返回false</returns>
        public bool IsBusy()
        {
            if (!_isInitialized) return false;
            return _mono.IsBusy();
        }

        /// <summary>
        /// 断开单色仪设备连接并释放资源
        /// </summary>
        public void Disconnect()
        {
            ConsoleLog.Write("单色仪断开连接开始", new { IsInitialized });
            if (_isInitialized && _mono != null)
            {
                Marshal.ReleaseComObject(_mono);
                _mono = null;
                _isInitialized = false;
            }
            ConsoleLog.Write("单色仪断开连接完成", new { IsInitialized });
        }
    }
}
