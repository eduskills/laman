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
            try
            {
                if (_mono == null)
                {
                    _mono = new MonochromatorClass();
                }

                _mono.Uniqueid = deviceId;
                _mono.Load();

                if (simulationMode)
                {
                    _mono.Initialize(false, true);
                }
                else
                {
                    _mono.OpenCommunications();
                    _mono.Initialize(true, false);
                }

                _isInitialized = true;
            }
            catch (Exception ex)
            {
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
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoWavelength(wavelength);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
        }

        /// <summary>
        /// 获取单色仪当前波长
        /// </summary>
        /// <returns>当前波长值(nm)</returns>
        /// <exception cref="InvalidOperationException">单色仪未初始化时抛出异常</exception>
        public double GetCurrentWavelength()
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            return _mono.GetCurrentWavelength();
        }

        /// <summary>
        /// 获取光栅列表
        /// </summary>
        /// <returns>光栅列表</returns>
        public object GetGratings()
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            object oGratings;
            double dCurrTurr;
            _mono.GetCurrentGrating(out dCurrTurr, out oGratings);
            return oGratings;
        }

        /// <summary>
        /// 获取当前光栅的索引
        /// </summary>
        /// <returns>当前光栅的索引</returns>
        public int GetCurrentGratingTurret()
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            return _mono.GetCurrentTurret();
        }

        /// <summary>
        /// 设置单色仪光栅
        /// </summary>
        /// <param name="turretIndex">光栅索引</param>
        public void SetGrating(int turretIndex)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoTurret(turretIndex);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
        }

        /// <summary>
        /// 检查子项目是否安装
        /// </summary>
        /// <param name="item">子项目类型</param>
        /// <returns>是否安装</returns>
        public bool IsSubItemInstalled(MonoSubItemType item)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            return _mono.IsSubItemInstalled(item);
        }

        /// <summary>
        /// 获取狭缝宽度
        /// </summary>
        /// <param name="location">狭缝位置</param>
        /// <returns>狭缝宽度</returns>
        public double GetCurrentSlitWidth(SlitLocation location)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            return _mono.GetCurrentSlitWidth(location);
        }

        /// <summary>
        /// 设置狭缝宽度
        /// </summary>
        /// <param name="location">狭缝位置</param>
        /// <param name="width">目标宽度</param>
        public void SetSlitWidth(SlitLocation location, double width)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoSlitWidth(location, width);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
        }

        /// <summary>
        /// 获取反射镜位置
        /// </summary>
        /// <param name="location">反射镜位置 (Entrance or Exit)</param>
        /// <returns>当前位置 (Front or Side)</returns>
        public MirrorLocation GetCurrentMirrorPosition(MirrorLocation location)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            return _mono.GetCurrentMirrorPosition(location);
        }

        /// <summary>
        /// 设置反射镜位置
        /// </summary>
        /// <param name="mirror">反射镜 (Entrance or Exit)</param>
        /// <param name="position">目标位置 (Front or Side)</param>
        public void SetMirrorPosition(MirrorLocation mirror, MirrorLocation position)
        {
            if (!_isInitialized) throw new InvalidOperationException("单色仪未连接");
            _mono.MovetoMirrorPosition(mirror, position);
            while (_mono.IsBusy()) System.Threading.Thread.Sleep(100);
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
            if (_isInitialized && _mono != null)
            {
                Marshal.ReleaseComObject(_mono);
                _mono = null;
                _isInitialized = false;
            }
        }
    }
}
