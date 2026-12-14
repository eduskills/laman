// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 09:26:05
// @Description : CCD设备控制、采集超时检测与恢复。
using JYCCDLib;
using JYSYSTEMLIBLib;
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
            if (_ccdDevice == null)
            {
                _ccdDevice = new JYCCDLib.JYMCDClass();
            }

            _simulationMode = simulationMode;
            _ccdDevice.Uniqueid = deviceId;

            _ccdDevice._IJYDeviceReqdEvents_Event_Initialize += OnCCDEvent_Initialized;
            _ccdDevice.OperationStatus += OnCCDEvent_OperationStatus;
            _ccdDevice.Update += OnCCDEvent_Update;

            _ccdDevice.Load();

            try
            {
                if (!_simulationMode) { 
                    _ccdDevice.OpenCommunications();
                 }

                _isConnected = true;
                Console.WriteLine($"连接CCD设备【{_ccdDevice.Name}】成功。");
                return true;
            }
            catch (Exception ex)
            {
                _simulationMode = true;
                Console.WriteLine($"OpenCommunications失败，转为模拟模式: {ex}");
                throw new Exception($"OpenCommunications失败，转为模拟模式: {ex.Message}");
            }
        }

        /// <summary>
        /// 初始化CCD设备
        /// </summary>
        /// <param name="forceInit">是否强制初始化</param>
        /// <returns>初始化结果</returns>
        public bool Initialize(bool forceInit = false)
        {
            if (!_isConnected)
            {
                throw new Exception("设备未连接！");
            }
            try
            {

                bool force = forceInit || _isInitialized;
                _isInitialized = false;
                ParametersSetted = false;
                _ccdDevice.Initialize(force, _simulationMode);

                _isInitialized = true;
                Console.WriteLine($"初始化CCD设备成功");
                return true;
            }
            catch (Exception ex)
            {
                // _ccdDevice.Initialize(false, true);
                Console.WriteLine($"初始化CCD设备失败: {ex}");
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
            width = 0;
            height = 0;
            if (!_isConnected) return false;
            try
            {
                _ccdDevice.GetChipSize(out width, out height);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取CCD芯片尺寸失败: {ex.Message}");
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
                    _ccdDevice.Gain = parameters.Gain.Token;
                }

                // ADC
                if (parameters.ADC != null)
                {
                    _ccdDevice.SelectADC((jyADCType)parameters.ADC.Token);
                }

                // Integration Time
                _ccdDevice.IntegrationTime = parameters.IntegrationTime;

                // Acquisition Format
                _ccdDevice.DefineAcquisitionFormat(parameters.Mode, 1);

                // Area Definition
                int width = (parameters.XEnd - parameters.XStart + 1);
                int height = (parameters.YEnd - parameters.YStart + 1);
                _ccdDevice.DefineArea(1, parameters.XStart, parameters.YStart, width, height, parameters.XBin, parameters.YBin);
                Console.WriteLine($"DefineArea: 1, {parameters.XStart}, {parameters.YStart}, {width}, {height}, {parameters.XBin}, {parameters.YBin}");

                CCDAcquisition.WaitUntilReady(_ccdDevice);
                ParametersSetted = true;

                Console.WriteLine($"Gain: {_ccdDevice.Gain}");
                int x, y;
                _ccdDevice.GetChipSize(out x, out y);
                Console.WriteLine($"xChip, yChip: {width}, {height}");
                Console.WriteLine($"ADC: {_ccdDevice.CurrentADC}");

                return true;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"设置CCD参数失败: {ex.Message}");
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
            if (!_isInitialized) return false;
            try
            {
                _ccdDevice.IntegrationTime = integrationTime;
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"设置曝光时间失败: {ex.Message}");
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
                _ccdDevice.StartAcquisition(openShutter);
                _acquisitionTimer = System.Diagnostics.Stopwatch.StartNew();
                return true;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, started);
            }
            catch (Exception ex)
            {
                _isAcquisitionBusy = false;
                Console.WriteLine($"启动数据采集失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>停止CCD采集并清除采集计时状态。</summary>
        public bool StopAcquisition()
        {
            if (!_isConnected) return false;
            try
            {
                _ccdDevice.StopAcquisition();
                _isAcquisitionBusy = false;
                _acquisitionTimer = null;
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"停止数据采集失败: {ex.Message}");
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
                _ccdDevice.DoAcquisition(openShutter);
                await CCDAcquisition.WaitUntilCompleteAsync(_ccdDevice, timeout);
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
                    _acquisitionTimer = null;
                return !_isAcquisitionBusy;
            }
            catch (TimeoutException ex)
            {
                throw RecoverAfterTimeout(ex, true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查采集状态失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>超时后清除本次结果及参数状态，并尝试停止采集和强制初始化。</summary>
        private TimeoutException RecoverAfterTimeout(TimeoutException timeout, bool acquisitionStarted)
        {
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
            if (!_isConnected) return null;
            try
            {
                ccdResult = _ccdDevice.GetResult();
                return ccdResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取采集结果失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>获取本次采集的首个数据对象。</summary>
        public IJYDataObject GetDataObject()
        {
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

                return ccdData;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取数据对象失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 断开CCD设备连接
        /// </summary>
        public void Disconnect()
        {
            if (_isConnected && _ccdDevice != null)
            {
                _isInitialized = false;
                _ccdDevice.CloseCommunications();
                _isConnected = false;
                _ccdDevice = null;
            }
        }

        //=============================================
        /// <summary>初始化后输出设备信息。</summary>
        public void OnCCDEvent_Initialized(int status, JYSYSTEMLIBLib.IJYEventInfo eventInfo)
        {
            Console.WriteLine("OnCCDEvent_Initialized: ");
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
        }

        //=============================================
        /// <summary>处理有效采集更新并保存数据。</summary>
        public void OnCCDEvent_Update(int updateType, JYSYSTEMLIBLib.IJYEventInfo eventInfo)
        {
            Console.WriteLine("OnCCDEvent_Update:");
            string msg;
            Object dataArray;

            // Update type 100 indicates that this is a data update. Currently the 
            // only type of update event fired by the ccd object
            if (updateType != 100 || _discardAcquisitionUpdates)
                return;


            try
            {
                Console.WriteLine("Getting Result Object...");
                ccdResult = eventInfo.GetResult();
            }
            catch (Exception ex)
            {
                string sErr = string.Copy("Failed During Acquistion: Get Result Obj Failed");
                msg = string.Format("{0}\r\n{1}", sErr, ex.Message);

                Console.WriteLine(msg);
                throw new Exception(msg);
            }

            try
            {
                // Process the data. The following simply retrieves the dataObject 
                // from the result that carries it. This data object will be used in 
                // the event an attempt is made to save the data.
                Console.WriteLine("Getting Data Object...");
                ccdData = ccdResult.GetFirstDataObject();
                if (ccdData == null)
                {
                    string sErr = string.Copy("GetFirstDataObject() Failed: Did notGet Data Object");
                    Console.WriteLine(sErr);
                    throw new Exception(sErr);
                }

                ccdData.Save(_lastSaveFileName);

            }
            catch (Exception ex)
            {
                string sErr = string.Copy("Failed During Acquistion: Get Data Obj Failed");
                msg = string.Format("{0}\r\n{1}", sErr, ex.Message);
                Console.WriteLine(sErr);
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
                ex.ToString();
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
                ex.ToString();
                dVal = 10;
            }

            return dVal;
        }

        /// <summary>枚举支持的增益参数。</summary>
        public List<GainParameters> GetGains()
        {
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

            return gainList;
        }

        /// <summary>枚举支持的ADC参数。</summary>
        public List<ADCParameters> GetADCs()
        {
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

            return adcList;
        }
    }
}
