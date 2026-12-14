// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : CCD控制接口及参数设置、采集保存过程日志。
using JYCCDLib;
using JYSYSTEMLIBLib;
using RamanSpectrometer.Api.Lib;
using RamanSpectrometer.Api.Models;
using RemanSpectrometer.Api.Lib;
using RemanSpectrometer.Api.Models;
using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web.Http;
using System.Xml.Linq;

namespace RamanSpectrometer.Api.Controllers
{
    /// <summary>
    /// CCD控制器，提供CCD设备的Web API接口
    /// </summary>
    public class CCDController : ApiController
    {
        /// <summary>
        /// CCD设备实例
        /// </summary>
        public static readonly CCDDevice _ccdDevice = new CCDDevice();

        /// <summary>
        /// CCD结果处理器实例
        /// </summary>
        private static CCDResultProcessor _resultProcessor = new CCDResultProcessor();

        /// <summary>
        /// 结果文件保存路径
        /// </summary>
        private static readonly string ResultsPath = ConfigurationManager.AppSettings["ResultsPath"] ?? @"C:\RamanResults";

        /// <summary>
        /// 连接CCD设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>连接结果</returns>
        [HttpGet]
        [Route("api/ccd/connect")]
        public IHttpActionResult Connect(string deviceId, bool simulationMode = false)
        {

            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            try
            {
                _ccdDevice.Connect(deviceId, simulationMode);
                return Ok(new { Success = true, Message = "CCD设备连接成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 初始化CCD设备
        /// </summary>
        /// <returns>初始化结果</returns>
        [HttpGet]
        [Route("api/ccd/initialize")]
        public IHttpActionResult Initialize()
        {
            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            try
            {
                _ccdDevice.Initialize();
                return Ok(new { Success = true, Message = "CCD设备初始化成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取CCD设备状态
        /// </summary>
        /// <returns>设备状态信息，包括连接状态、初始化状态和采集状态</returns>
        [HttpGet]
        [Route("api/ccd/status")]
        public IHttpActionResult GetStatus()
        {
            try
            {
                var status = new
                {
                    IsConnected = _ccdDevice.IsConnected,
                    IsInitialized = _ccdDevice.IsInitialized,
                    IsAcquisitionBusy = _ccdDevice.IsAcquisitionAndSaving,
                    SimulationMode = _ccdDevice.SimulationMode,
                    ParametersSetted = _ccdDevice.ParametersSetted
                };
                return Ok(status);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取CCD设备当前参数设置
        /// </summary>
        /// <returns>当前参数设置</returns>
        [HttpGet]
        [Route("api/ccd/parameters")]
        public IHttpActionResult GetParameters()
        {
            if (!_ccdDevice.IsConnected)
            {
                throw new Exception("设备未连接！");
            }

            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            CCDParameters parameters = new CCDParameters();
            try
            {
                // get Integration Time
                parameters.IntegrationTime = _ccdDevice.GetIntegrationTime();
                parameters.Gain = new GainParameters();
                parameters.Gain.Token = _ccdDevice.JYMCDClass.Gain;
                parameters.ADC = new ADCParameters();
                parameters.ADC.Token = _ccdDevice.JYMCDClass.CurrentADC;
                return Ok(parameters);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取CCD设备当前参数设置
        /// </summary>
        /// <returns>当前参数设置</returns>
        //[HttpGet]
        //[Route("api/ccd/parameters/gains")]
        //public IHttpActionResult GetGains()
        //{
        //    if (!_ccdDevice.IsConnected)
        //    {
        //        throw new Exception("设备未连接！");
        //    }

        //    try
        //    {
        //        // get Integration Time
        //        var parameters = _ccdDevice.GetGains();
        //        // get Gain
        //        return Ok(parameters);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
        //    }
        //}

        /// <summary>
        /// 获取CCD设备当前参数设置
        /// </summary>
        /// <returns>当前参数设置</returns>
        //[HttpGet]
        //[Route("api/ccd/parameters/ADCs")]
        //public IHttpActionResult GetADCs()
        //{
        //    if (!_ccdDevice.IsConnected)
        //    {
        //        throw new Exception("设备未连接！");
        //    }

        //    try
        //    {
        //        // get Integration Time
        //        var parameters = _ccdDevice.GetADCs();
        //        // get Gain
        //        return Ok(parameters);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
        //    }
        //}

        /// <summary>
        /// 设置CCD测试参数
        /// </summary>
        /// <param name="parameters">CCD参数对象，包含曝光时间、增益、ADC、采集模式和区域设置等</param>
        /// <returns>设置结果</returns>
        [HttpPost]
        [Route("api/ccd/parameters")]
        public IHttpActionResult SetParameters([FromBody] CCDParameters parameters)
        {
            if (!_ccdDevice.IsConnected)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未连接！" });
            }

            if (parameters == null)
            {
                return BadRequest("无效的参数");
            }

            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            try
            {
                _ccdDevice.SetParameters(parameters);
                return Ok(new { Success = true, Message = "CCD参数设置成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        ///// <summary>
        ///// 启动CCD测量
        ///// </summary>
        ///// <param name="openShutter">是否打开快门，默认为true</param>
        ///// <returns>启动结果</returns>
        //[HttpGet]
        //[Route("api/ccd/start")]
        //public IHttpActionResult StartMeasurement(bool openShutter = true)
        //{
        //    try
        //    {
        //        _ccdDevice.StartAcquisition(openShutter);
        //        return Ok(new { Success = true, Message = "CCD测量已启动" });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
        //    }
        //}

        /// <summary>
        /// 启动CCD测量并保存结果
        /// </summary>
        /// <param name="request">
        /// fileName: 文件名
        /// 
        /// openShutter: 是否打开快门，默认true
        /// </param>
        /// <returns>启动结果</returns>
        [HttpPost]
        [Route("api/ccd/start_measurement")]
        public IHttpActionResult StartMeasurementAndSave([FromBody] MeasurementRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.FileName))
            {
                return BadRequest("文件名不能为空");
            }

            try
            {
                if (!_ccdDevice.ParametersSetted)
                {
                    return Ok(new { Success = false, Message = "请先设置CCD参数" });
                }

                if (_ccdDevice.IsAcquisitionAndSaving)
                {
                    return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
                }

                // Ensure the results directory exists
                ConsoleLog.Write("CCD 创建结果目录开始", new { ResultsPath });
                Directory.CreateDirectory(ResultsPath);
                ConsoleLog.Write("CCD 创建结果目录完成", new { ResultsPath });
                String filePath = Path.Combine(ResultsPath, request.FileName);
                _ccdDevice.LastSaveFileName = filePath;
                ConsoleLog.Write("CCD 设置结果保存路径", new { filePath, request.OpenShutter });

                //System.Threading.Tasks.Task.Run(() =>
                //{
                try
                {
                    _ccdDevice.IsAcquisitionAndSaving = true;
                    ConsoleLog.Write("Starting CCD measurement...");
                    _ccdDevice.StartAcquisition(request.OpenShutter);

                    ConsoleLog.Write("Waiting for acquisition to complete...");
                    while (!_ccdDevice.IsAcquisitionComplete())
                    {
                        // Wait for the acquisition to complete
                        System.Threading.Thread.Sleep(100);
                    }

                    ConsoleLog.Write("Acquisition complete, processing result...");

                    var ccdResult = _ccdDevice.GetResult();
                    ConsoleLog.Write("Get first data object...");
                    var ccdData = _ccdDevice.GetDataObject();
                    if (ccdData == null)
                    {
                        ConsoleLog.Write("No data object found in the result.");
                        return Ok(new { Success = false, Message = $"No data object found in the result." });
                    }
                    ConsoleLog.Write("CCD 保存结果开始", new { filePath });
                    ccdData.Save(filePath);
                    ConsoleLog.Write("CCD 保存结果完成", new { filePath });
                    return Ok(new { Success = true, Message = $"CCD Measurement success, data save to [{filePath}]" });
                }
                catch (Exception ex)
                {
                    ConsoleLog.Error(ex);
                    // Log the exception
                    ConsoleLog.Write($"Measurement failed: {ex.Message}");
                    return Ok(new { Success = false, Message = $"Measurement failed: {ex.Message}" });
                }
                finally
                {
                    _ccdDevice.IsAcquisitionAndSaving = false;
                    ConsoleLog.Write("CCD 测量及保存流程结束", new { _ccdDevice.IsConnected, _ccdDevice.IsInitialized, _ccdDevice.IsAcquisitionAndSaving });
                }
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取CCD测试结果
        /// </summary>
        /// <returns>处理后的测试结果数据</returns>
        [HttpGet]
        [Route("api/ccd/result")]
        public IHttpActionResult GetResult()
        {
            if (!_ccdDevice.IsConnected)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未连接！" });
            }

            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            if (_ccdDevice.ccdResult == null)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "还未测量，请先进行测量！" });
            }

            try
            {
                //var processedResult = _resultProcessor.ProcessResult(_ccdDevice.ccdResult);
                var ccdData = _ccdDevice.ccdResult.GetFirstDataObject();
                ccdData.GetDataAsArray(out object dataArray, true, 1);
                return Ok(dataArray);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        ///// <summary>
        ///// 保存CCD测试结果到文件
        ///// </summary>
        ///// <param name="fileName">文件名，为空时自动生成</param>
        ///// <returns>保存结果，包含文件路径</returns>
        //[HttpGet]
        //[Route("api/ccd/save")]
        //public IHttpActionResult SaveResult(string fileName = "")
        //{
        //    try
        //    {
        //        // Ensure the results directory exists
        //        Directory.CreateDirectory(ResultsPath);

        //        var result = _ccdDevice.GetResult();
        //        var processedResult = _resultProcessor.ProcessResult(result);
        //        string filePath = _resultProcessor.SaveResultToFile(processedResult, fileName, ResultsPath);
        //        return Ok(new { Success = true, Message = "CCD测试结果保存成功", FilePath = filePath });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
        //    }
        //}

        ///// <summary>
        ///// 下载CCD测试结果文件
        ///// </summary>
        ///// <param name="fileName">文件名</param>
        ///// <returns>文件下载响应</returns>
        //[HttpGet]
        //[Route("api/ccd/download")]
        //public HttpResponseMessage DownloadResult(string fileName)
        //{
        //    try
        //    {
        //        // Sanitize the file name to prevent path traversal attacks
        //        string safeFileName = Path.GetFileName(fileName);
        //        string filePath = Path.Combine(ResultsPath, safeFileName);

        //        if (!File.Exists(filePath))
        //        {
        //            return new HttpResponseMessage(HttpStatusCode.NotFound)
        //            {
        //                Content = new StringContent("File not found.")
        //            };
        //        }

        //        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        //        var result = new HttpResponseMessage(HttpStatusCode.OK)
        //        {
        //            Content = new StreamContent(stream)
        //        };
        //        result.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        //        result.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
        //        {
        //            FileName = safeFileName
        //        };
        //        return result;
        //    }
        //    catch (Exception ex)
        //    {
        //        return new HttpResponseMessage(HttpStatusCode.InternalServerError)
        //        {
        //            Content = new StringContent(ex.Message)
        //        };
        //    }
        //}

        /// <summary>
        /// 断开CCD设备连接
        /// </summary>
        /// <returns>断开连接结果</returns>
        [HttpGet]
        [Route("api/ccd/disconnect")]
        public IHttpActionResult Disconnect()
        {
            if (_ccdDevice.IsAcquisitionAndSaving)
            {
                return Content(HttpStatusCode.Conflict, new { Message = "设备正在采集中" });
            }

            try
            {
                _ccdDevice.Disconnect();
                return Ok(new { Success = true, Message = "CCD设备已断开连接" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }
    }
}
