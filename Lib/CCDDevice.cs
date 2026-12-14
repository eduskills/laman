// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : CCD设备控制、操作参数日志、采集超时检测与恢复。
using JYCCDLib;
using JYSYSTEMLIBLib;
using RamanSpectrometer.Api.Lib;
using RemanSpectrometer.Api.Models;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace RemanSpectrometer.Api.Lib
{
    /// <summary>
    /// CCD设备控制类，提供CCD设备的基本操作功能
    /// </summary>
    public class CCDDevice
    {
        /// <summary>
        /// CCD设备实例
        /// </summary>
        private JYMCDClass _ccdDevice;
        
        /// <summary>
        /// 设备连接状态
        /// </summary>
        private bool _isConnected = false;
        
        /// <summary>
        /// 设备初始化状态
        /// </summary>
        private bool _isInitialized = false;

        // JY data definition
        public JYSYSTEMLIBLib.IJYDataObject ccdData;
        public JYSYSTEMLIBLib.IJYResultsObject ccdResult;

        /// <summary>
        /// 设备采集状态
        /// </summary>
        private bool _isAcquisitionBusy = false;
        private bool _simulationMode = false;
        private System.Diagnostics.Stopwatch _acquisitionTimer;
        private TimeSpan _acquisitionTimeout;
        private bool _discardAcquisitionUpdates;

        private string _lastSaveFileName;

        /// <summary>
        /// 获取设备连接状态
        /// </summary>
        public bool IsConnected {
            get { return _isConnected; }
            set { _isConnected = value; }
        }
        
        /// <summary>
        /// 获取设备初始化状态
        /// </summary>
        public bool IsInitialized
        {
            get { return _isInitialized; }
            set { _isInitialized = value; }
        }

        public bool SimulationMode
        {
            get { return _simulationMode; }
            set { _simulationMode = value; }
        }

        /// <summary>
        /// 获取设备采集状态
        /// </summary>
        public bool IsAcquisitionAndSaving { get; set; }

        /// <summary>
        /// 参数是否已设置
        /// </summary>
        public bool ParametersSetted
        {
            get; set;
        }

        public JYMCDClass JYMCDClass
        {
            set
            {
                _ccdDevice = value;
            }
            get
            {
                return _ccdDevice;
            }
        }

        public string LastSaveFileName
        {
            get { return _lastSaveFileName; }
            set { _lastSaveFileName = value; }
        }

        /// <summary>
        /// 连接CCD设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>连接结果</returns>
        public bool Connect(string deviceId, bool simulationMode = false)
        {
            ConsoleLog.Write("CCD 连接开始", new { deviceId, simulationMode });
            _isConnected = false;
            _isInitialized = false;
            ParametersSetted = false;
            if (_ccdDevice == null)
            {
                _ccdDevice = new JYCCDLib.JYMCDClass();
            }

            _simulationMode = simulationMode;
            _ccdDevice.Uniqueid = deviceId;

            _ccdDevice._IJYDeviceReqdEvents_Event_Initialize += OnCCDEvent_Initialized;
            _ccdDevice.OperationStatus += OnCCDEvent_OperationStatus;
            _ccdDevice.Update += OnCCDEvent_Update;

            ConsoleLog.Write("CCD Load 加载配置开始", new { deviceId });
            _ccdDevice.Load();
            ConsoleLog.Write("CCD Load 加载配置完成");

            try
            {
                if (!_simulationMode) { 
                    ConsoleLog.Write("CCD OpenCommunications 打开通信开始");
                    _ccdDevice.OpenCommunications();
                    ConsoleLog.Write("CCD OpenCommunications 打开通信完成");
                 }

                _isConnected = true;
                ConsoleLog.Write("CCD 连接完成", new { IsConnected, IsInitialized, SimulationMode });
                ConsoleLog.Write($"连接CCD设备【{_ccdDevice.Name}】成功。");
                return true;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"OpenCommunications失败: {ex}");
                throw new InvalidOperationException($"OpenCommunications失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 初始化CCD设备
        /// </summary>
        /// <param name="forceInit">是否强制初始化</param>
        /// <returns>初始化结果</returns>
        public bool Initialize(bool forceInit = false)
        {
            ConsoleLog.Write("CCD 初始化开始", new { forceInit, IsConnected, IsInitialized, SimulationMode });
            if (!_isConnected)
            {
                throw new Exception("设备未连接！");
            }
            try
            {

                bool force = forceInit || _isInitialized;
                _isInitialized = false;
                ParametersSetted = false;
                ConsoleLog.Write("CCD SDK Initialize 调用开始", new { force, simulationMode = _simulationMode });
                _ccdDevice.Initialize(force, _simulationMode);

                _isInitialized = true;
                ConsoleLog.Write("CCD 初始化完成", new { IsConnected, IsInitialized, ParametersSetted });
                ConsoleLog.Write($"初始化CCD设备成功");
                return true;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                // _ccdDevice.Initialize(false, true);
                ConsoleLog.Write($"初始化CCD设备失败: {ex}");
                throw new InvalidOperationException($"初始化CCD设备失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取CCD芯片尺寸
        /// </summary>
        /// <param name="width">输出参数，芯片宽度</param>
        /// <param name="height">输出参数，芯片高度</param>
        /// <returns>获取结果</returns>
        public bool GetChipSize(out int width, out int height)
        {
            ConsoleLog.Write("CCD 获取芯片尺寸开始", new { IsConnected });
            width = 0;
            height = 0;
            if (!_isConnected) return false;
            try
            {
                _ccdDevice.GetChipSize(out width, out height);
                ConsoleLog.Write("CCD 获取芯片尺寸完成", new { width, height });
                return true;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"获取CCD芯片尺寸失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 设置所有CCD参数
        /// </summary>
        /// <param name="parameters">包含所有CCD参数的对象</param>
        /// <returns>设置结果</returns>
        public bool SetParameters(CCDParameters parameters)
        {
            ConsoleLog.Write("CCD 设置参数开始", new { parameters, IsConnected, IsInitialized, ParametersSetted });
            if (!_isInitialized)
            {
                throw new Exception("设备未初始化！");
            }
            ParametersSetted = false;
            try
            {
                // Gain
                if (parameters.Gain != null)
                {
                    ConsoleLog.Write("CCD 设置Gain开始", new { parameters.Gain.Token });
                    _ccdDevice.Gain = parameters.Gain.Token;
                    ConsoleLog.Write("CCD 设置Gain完成");
                }

                // ADC
                if (parameters.ADC != null)
                {
                    ConsoleLog.Write("CCD SelectADC开始", new { parameters.ADC.Token });
                    _ccdDevice.SelectADC((jyADCType)parameters.ADC.Token);
                    ConsoleLog.Write("CCD SelectADC完成");
                }

                // Integration Time
                ConsoleLog.Write("CCD 设置曝光时间开始", new { parameters.IntegrationTime, Unit = "毫秒" });
                _ccdDevice.IntegrationTime = parameters.IntegrationTime;
                ConsoleLog.Write("CCD 设置曝光时间完成");

                // Acquisition Format
                ConsoleLog.Write("CCD DefineAcquisitionFormat开始", new { parameters.Mode, AreaCount = 1 });
                _ccdDevice.DefineAcquisitionFormat(parameters.Mode, 1);
                ConsoleLog.Write("CCD DefineAcquisitionFormat完成");

                // Area Definition
                int width = (parameters.XEnd - parameters.XStart + 1);
                int height = (parameters.YEnd - parameters.YStart + 1);
                ConsoleLog.Write("CCD DefineArea开始", new { Area = 1, parameters.XStart, parameters.YStart, width, height, parameters.XBin, parameters.YBin });
                _ccdDevice.DefineArea(1, parameters.XStart, parameters.YStart, width, height, parameters.XBin, parameters.YBin);
                ConsoleLog.Write("CCD DefineArea完成");
                ConsoleLog.Write($"DefineArea: 1, {parameters.XStart}, {parameters.YStart}, {width}, {height}, {parameters.XBin}, {parameters.YBin}");

                CCDAcquisition.WaitUntilReady(_ccdDevice);
                ParametersSetted = true;
                ConsoleLog.Write("CCD 设置参数完成", new { IsInitialized, ParametersSetted });

                ConsoleLog.Write($"Gain: {_ccdDevice.Gain}");
                int x, y;
                _ccdDevice.GetChipSize(out x, out y);
                ConsoleLog.Write("CCD 实际芯片尺寸", new { Width = x, Height = y });
                ConsoleLog.Write($"ADC: {_ccdDevice.CurrentADC}");

                return true;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, false);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"设置CCD参数失败: {ex.Message}");
                throw new InvalidOperationException($"设置CCD参数失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置CCD曝光时间
        /// </summary>
        /// <param name="integrationTime">曝光时间（毫秒）</param>
        /// <returns>设置结果</returns>
        public bool SetIntegrationTime(double integrationTime)
        {
            ConsoleLog.Write("CCD 设置曝光时间开始", new { integrationTime, Unit = "毫秒", IsInitialized });
            if (!_isInitialized) return false;
            try
            {
                _ccdDevice.IntegrationTime = integrationTime;
                ConsoleLog.Write("CCD 设置曝光时间完成");
                return true;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"设置曝光时间失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 启动CCD数据采集
        /// </summary>
        /// <param name="openShutter">是否打开快门，默认为true</param>
        /// <returns>启动结果</returns>
        public bool StartAcquisition(bool openShutter = true)
        {
            ConsoleLog.Write("CCD 启动采集开始", new { openShutter, IsConnected, IsInitialized, ParametersSetted, LastSaveFileName });
            if (!_isConnected) throw new InvalidOperationException("设备未连接！");
            if (!_isInitialized) throw new InvalidOperationException("设备未初始化！");
            if (!ParametersSetted)
            {
                throw new Exception("请先设置CCD参数！");
            }
            bool started = false;
            try
            {
                CCDAcquisition.WaitUntilReady(_ccdDevice);
                _acquisitionTimeout = CCDAcquisition.GetCompletionTimeout(_ccdDevice);
                ccdResult = null;
                ccdData = null;
                _discardAcquisitionUpdates = false;
                _isAcquisitionBusy = true;
                started = true;
                ConsoleLog.Write("CCD SDK StartAcquisition调用开始", new { openShutter, TimeoutMilliseconds = _acquisitionTimeout.TotalMilliseconds });
                _ccdDevice.StartAcquisition(openShutter);
                _acquisitionTimer = System.Diagnostics.Stopwatch.StartNew();
                ConsoleLog.Write("CCD 采集已启动");
                return true;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, started);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                _isAcquisitionBusy = false;
                ConsoleLog.Write($"启动数据采集失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>停止CCD采集并清除采集计时状态。</summary>
        public bool StopAcquisition()
        {
            ConsoleLog.Write("CCD 停止采集开始", new { IsConnected });
            if (!_isConnected) return false;
            try
            {
                _ccdDevice.StopAcquisition();
                _isAcquisitionBusy = false;
                _acquisitionTimer = null;
                ConsoleLog.Write("CCD 停止采集完成");
                return true;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"停止数据采集失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 发起SDK后台采集并等待完成，等待期间执行超时检查
        /// </summary>
        /// <param name="openShutter">是否打开快门，默认为true</param>
        /// <returns>启动结果</returns>
        public async Task<bool> StartAcquisitionBackground(bool openShutter = true)
        {
            ConsoleLog.Write("CCD 后台采集开始", new { openShutter, IsConnected, IsInitialized, ParametersSetted });
            if (!_isConnected) throw new InvalidOperationException("设备未连接！");
            if (!_isInitialized) throw new InvalidOperationException("设备未初始化！");
            if (!ParametersSetted) throw new InvalidOperationException("请先设置CCD参数！");
            bool started = false;
            try
            {
                CCDAcquisition.WaitUntilReady(_ccdDevice);
                var timeout = CCDAcquisition.GetCompletionTimeout(_ccdDevice);
                ccdResult = null;
                ccdData = null;
                _discardAcquisitionUpdates = false;
                started = true;
                ConsoleLog.Write("CCD SDK DoAcquisition调用开始", new { openShutter });
                _ccdDevice.DoAcquisition(openShutter);
                ConsoleLog.Write("CCD SDK DoAcquisition已返回");
                await CCDAcquisition.WaitUntilCompleteAsync(_ccdDevice, timeout);
                ConsoleLog.Write("CCD 后台采集完成");
                return true;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, started);
            }
        }

        /// <summary>
        /// 检查CCD数据采集是否完成
        /// </summary>
        /// <returns>采集是否完成</returns>
        public bool IsAcquisitionComplete()
        {
            if (!_isConnected) throw new InvalidOperationException("设备未连接！");
            try
            {
                _isAcquisitionBusy = !CCDAcquisition.IsComplete(_ccdDevice, _acquisitionTimer, _acquisitionTimeout);
                if (!_isAcquisitionBusy)
                {
                    if (_acquisitionTimer != null)
                        ConsoleLog.Write("CCD 采集完成", new { ElapsedMilliseconds = _acquisitionTimer.ElapsedMilliseconds });
                    _acquisitionTimer = null;
                }
                return !_isAcquisitionBusy;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, true);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"检查采集状态失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>超时后清除本次结果及参数状态，并尝试停止采集和强制初始化。</summary>
        private TimeoutException RecoverAfterTimeout(TimeoutException timeout, bool acquisitionStarted)
        {
            ConsoleLog.Write("CCD 清除超时采集状态", new { acquisitionStarted, IsConnected, IsInitialized });
            ParametersSetted = false;
            _discardAcquisitionUpdates = true;
            ccdResult = null;
            ccdData = null;
            _acquisitionTimer = null;
            _isAcquisitionBusy = false;
            return CCDAcquisition.Recover(_ccdDevice, timeout, acquisitionStarted, () => Initialize(true));
        }

        /// <summary>
        /// 获取CCD采集结果
        /// </summary>
        /// <returns>采集结果对象</returns>
        public IJYResultsObject GetResult()
        {
            ConsoleLog.Write("CCD 读取采集结果开始", new { IsConnected });
            if (!_isConnected) return null;
            try
            {
                ccdResult = _ccdDevice.GetResult();
                ConsoleLog.Write("CCD 读取采集结果完成", new { HasResult = ccdResult != null });
                return ccdResult;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"获取采集结果失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>获取本次采集的首个数据对象。</summary>
        public IJYDataObject GetDataObject()
        {
            ConsoleLog.Write("CCD 读取首个数据对象开始");
            if (ccdResult == null)
            {
                ccdResult = GetResult();
            }

            if (ccdResult == null)
            {
                return null;
            }

            try
            {
                ccdData = ccdResult.GetFirstDataObject();
                ConsoleLog.Write("CCD 读取首个数据对象完成", new { HasData = ccdData != null });
                return ccdData;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                ConsoleLog.Write($"获取数据对象失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 断开CCD设备连接
        /// </summary>
        public void Disconnect()
        {
            ConsoleLog.Write("CCD 断开连接开始", new { IsConnected, IsInitialized });
            if (_isConnected && _ccdDevice != null)
            {
                _isInitialized = false;
                ConsoleLog.Write("CCD CloseCommunications调用开始");
                _ccdDevice.CloseCommunications();
                ConsoleLog.Write("CCD CloseCommunications调用完成");
                _isConnected = false;
                _ccdDevice = null;
            }
            ConsoleLog.Write("CCD 断开连接完成", new { IsConnected, IsInitialized });
        }

        //=============================================
        /// <summary>初始化后输出设备信息。</summary>
        public void OnCCDEvent_Initialized(int status, JYSYSTEMLIBLib.IJYEventInfo eventInfo)
        {
            ConsoleLog.Write("CCD SDK 初始化事件", new { status });
            ConsoleLog.Write("OnCCDEvent_Initialized: ");
            int xPixels;
            int yPixels;
            // get properties of the ccd
            _ccdDevice.GetChipSize(out xPixels, out yPixels);
            Console.Write(
$@"Device init info:
    ChipX:      {xPixels}
    ChipY:      {yPixels}
    CCDName:    {_ccdDevice.Name}
    Description:{_ccdDevice.Description}
    FWVersion: {_ccdDevice.FirmwareVersion}
    IntegrationTime: {GetIntegrationTime()}
");

            //jyCCD.TemperatureSetPoint = 283.0;      // Kelvin
            //object otemp;
            //jyUnits tempUnits;
            //jyCCD.GetDefaultUnits(jyUnitsType.jyutTemperature,out tempUnits, out otemp);

            // set data file save type

            //InitializeInitIntegration();
            //InitializeAreaInfo();
            //InitializeGainSelect();
            //InitializeADCSelect();
        }

        //=============================================
        /// <summary>接收SDK设备操作状态通知。</summary>
        public void OnCCDEvent_OperationStatus(int status, JYSYSTEMLIBLib.IJYEventInfo eventInfo)
        {
            ConsoleLog.Write("CCD SDK 操作状态事件", new { status });
        }

        //=============================================
        /// <summary>处理有效采集更新并保存数据。</summary>
        public void OnCCDEvent_Update(int updateType, JYSYSTEMLIBLib.IJYEventInfo eventInfo)
        {
            ConsoleLog.Write("CCD SDK 数据更新事件", new { updateType, Discard = _discardAcquisitionUpdates });
            ConsoleLog.Write("OnCCDEvent_Update:");
            string msg;
            Object dataArray;

            // Update type 100 indicates that this is a data update. Currently the 
            // only type of update event fired by the ccd object
            if (updateType != 100 || _discardAcquisitionUpdates)
                return;


            try
            {
                ConsoleLog.Write("Getting Result Object...");
                ccdResult = eventInfo.GetResult();
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                string sErr = string.Copy("Failed During Acquistion: Get Result Obj Failed");
                msg = string.Format("{0}\r\n{1}", sErr, ex.Message);

                ConsoleLog.Write(msg);
                throw new Exception(msg);
            }

            try
            {
                // Process the data. The following simply retrieves the dataObject 
                // from the result that carries it. This data object will be used in 
                // the event an attempt is made to save the data.
                ConsoleLog.Write("Getting Data Object...");
                ccdData = ccdResult.GetFirstDataObject();
                if (ccdData == null)
                {
                    string sErr = string.Copy("GetFirstDataObject() Failed: Did notGet Data Object");
                    ConsoleLog.Write(sErr);
                    throw new Exception(sErr);
                }

                ConsoleLog.Write("CCD 事件结果保存开始", new { FileName = _lastSaveFileName });
                ccdData.Save(_lastSaveFileName);
                ConsoleLog.Write("CCD 事件结果保存完成", new { FileName = _lastSaveFileName });

            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                string sErr = string.Copy("Failed During Acquistion: Get Data Obj Failed");
                msg = string.Format("{0}\r\n{1}", sErr, ex.Message);
                ConsoleLog.Write(sErr);
                throw new Exception(sErr);
            }
        }

        //=============================================
        /// <summary>获取SDK默认曝光时间单位。</summary>
        private string GetIntegrationTimeUnits()
        {
            double dVal;
            Object oUnits;
            string timeUnits = "";
            jyUnits units = jyUnits.jyuMilliseconds;

            try
            {
                units = jyUnits.jyuUndefined;
                _ccdDevice.GetDefaultUnits(jyUnitsType.jyutTime, out units, out oUnits);
                timeUnits = (String)oUnits;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                timeUnits = "?";
            }

            return timeUnits;
        }

        //=============================================
        /// <summary>获取曝光时间用于设备信息展示。</summary>
        public double GetIntegrationTime()
        {
            double dVal;

            try
            {
                dVal = _ccdDevice.IntegrationTime;
                if (dVal <= 0)
                    dVal = 10;
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                dVal = 10;
            }

            return dVal;
        }

        /// <summary>枚举支持的增益参数。</summary>
        public List<GainParameters> GetGains()
        {
            ConsoleLog.Write("CCD 枚举Gain开始");
            int token;
            String sName;

            var gainList = new List<GainParameters>();
            token = _ccdDevice.GetFirstGain(out sName); 
            if (token == -1)
            {
                GainParameters  gain = new GainParameters();
                gain.Name = "NONE";
                gain.Token = token;
                gainList.Add(gain);
            }
            else
            {
                while (token != -1)
                {
                    GainParameters gain = new GainParameters();
                    gain.Name = sName;
                    gain.Token = token;
                    gainList.Add(gain);
                    token = _ccdDevice.GetNextGain(out sName);
                }
            }

            ConsoleLog.Write("CCD 枚举Gain完成", gainList);
            return gainList;
        }

        /// <summary>枚举支持的ADC参数。</summary>
        public List<ADCParameters> GetADCs()
        {
            ConsoleLog.Write("CCD 枚举ADC开始");
            int token;
            String sName;
            var adcList = new List<ADCParameters>();

            token = _ccdDevice.GetFirstADC(out sName);
            if (token == -1)
            {
                ADCParameters adc = new ADCParameters();
                adc.Name = "NONE";
                adc.Token = token;
                adcList.Add(adc);
            }
            else
            {
                while (token != -1)
                {
                    ADCParameters adc = new ADCParameters();
                    adc.Name = sName;
                    adc.Token = token;
                    adcList.Add(adc);
                    token = _ccdDevice.GetNextADC(out sName);
                }
            }

            ConsoleLog.Write("CCD 枚举ADC完成", adcList);
            return adcList;
        }
    }
}
