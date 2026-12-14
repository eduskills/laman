// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 单色仪控制接口及操作异常的控制台日志。
using RamanSpectrometer.Api.Lib;
using RamanSpectrometer.Api.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;
using JYSYSTEMLIBLib;

namespace RamanSpectrometer.Api.Controllers
{
    /// <summary>
    /// 单色仪控制器，提供单色仪设备的Web API接口
    /// </summary>
    public class MonoController : ApiController
    {
        /// <summary>
        /// 单色仪设备实例
        /// </summary>
        private static MonoDevice _monoDevice = new MonoDevice();

        /// <summary>
        /// 初始化单色仪设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="simulationMode">是否使用模拟模式，默认为true</param>
        /// <returns>初始化结果</returns>
        [HttpGet]
        [Route("api/mono/initialize")]
        public IHttpActionResult Initialize(string deviceId, bool simulationMode = true)
        {
            try
            {
                _monoDevice.Initialize(deviceId, simulationMode);
                return Ok(new { Success = true, Message = "单色仪设备初始化成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取单色仪设备状态
        /// </summary>
        /// <returns>设备状态信息</returns>
        [HttpGet]
        [Route("api/mono/status")]
        public IHttpActionResult GetStatus()
        {
            if (!_monoDevice.IsInitialized)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未初始化！" });
            }
            try
            {
                var status = new
                {
                    IsInitialized = _monoDevice.IsInitialized,
                    IsBusy = _monoDevice.IsBusy(),
                    CurrentWavelength = _monoDevice.GetCurrentWavelength(),
                    CurrentGratingTurret = _monoDevice.GetCurrentGratingTurret()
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
        /// 设置单色仪参数
        /// </summary>
        /// <param name="parameters">
        /// 单色仪参数对象<br/>
        /// Wavelength： 波长<br/>
        /// GratingTurret: 光栅索引<br/>
        /// SlitParameters.Location: 狭缝位置（0：Front_Entrance；1：Side_Entrance；2：Front_Exit；3：Side_Exit）<br/>
        /// SlitParameters.Width: 波长<br/>
        /// MirrorParameters.Mirror: 反射镜位置 (0: Entrance; 1: Exit)<br/>
        /// MirrorParameters.Position: 目标位置：（2：Front；3：Side）
        /// </param>
        /// <returns>设置结果</returns>
        [HttpPost]
        [Route("api/mono/parameters")]
        public IHttpActionResult SetParameters([FromBody] MonoParameters parameters)
        {
            if (!_monoDevice.IsInitialized)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未初始化！" });
            }
            if (parameters == null)
            {
                return BadRequest("无效的参数");
            }

            try
            {
                if (parameters.Wavelength.HasValue)
                {
                    _monoDevice.SetWavelength(parameters.Wavelength.Value);
                }
                if (parameters.GratingTurret.HasValue)
                {
                    _monoDevice.SetGrating(parameters.GratingTurret.Value);
                }
                if (parameters.Slit != null)
                {
                    _monoDevice.SetSlitWidth(parameters.Slit.Location, parameters.Slit.Width);
                }
                if (parameters.Mirror != null)
                {
                    _monoDevice.SetMirrorPosition(parameters.Mirror.Mirror, parameters.Mirror.Position);
                }
                return Ok(new { Success = true, Message = "单色仪参数设置成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取所有可用的光栅
        /// </summary>
        [HttpGet]
        [Route("api/mono/gratings")]
        public IHttpActionResult GetGratings()
        {
            if (!_monoDevice.IsInitialized)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未初始化！" });
            }
            try
            {
                return Ok(_monoDevice.GetGratings());
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取所有狭缝的状态
        /// </summary>
        [HttpGet]
        [Route("api/mono/slits")]
        public IHttpActionResult GetSlits()
        {
            if (!_monoDevice.IsInitialized)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未初始化！" });
            }
            try
            {
                var slitLocations = new[]
                {
                    SlitLocation.Front_Entrance,
                    SlitLocation.Front_Exit,
                    SlitLocation.Side_Entrance,
                    SlitLocation.Side_Exit
                };

                var slits = new List<object>();
                foreach (var location in slitLocations)
                {
                    if (_monoDevice.IsSubItemInstalled(MonoSubItemType.Slit_Front_Entrance + (int)location))
                    {
                        slits.Add(new
                        {
                            Location = location.ToString(),
                            LocationId = location,
                            Width = _monoDevice.GetCurrentSlitWidth(location)
                        });
                    }
                }
                return Ok(slits);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取所有反射镜的状态
        /// </summary>
        [HttpGet]
        [Route("api/mono/mirrors")]
        public IHttpActionResult GetMirrors()
        {
            if (!_monoDevice.IsInitialized)
            {
                return Content(HttpStatusCode.BadRequest, new { Message = "设备未初始化！" });
            }
            try
            {
                var mirrorLocations = new[]
                {
                    MirrorLocation.EntranceMirror,
                    MirrorLocation.ExitMirror
                };

                var mirrors = new List<object>();
                foreach (var location in mirrorLocations)
                {
                    if (_monoDevice.IsSubItemInstalled(MonoSubItemType.Mirror_Entrance + (int)location))
                    {
                        mirrors.Add(new
                        {
                            Location = location.ToString(),
                            Position = _monoDevice.GetCurrentMirrorPosition(location).ToString(),
                            PositionId = _monoDevice.GetCurrentMirrorPosition(location)
                        });
                    }
                }
                return Ok(mirrors);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 断开单色仪设备连接
        /// </summary>
        /// <returns>断开连接结果</returns>
        [HttpGet]
        [Route("api/mono/disconnect")]
        public IHttpActionResult Disconnect()
        {
            try
            {
                _monoDevice.Disconnect();
                return Ok(new { Success = true, Message = "单色仪设备已断开连接" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }
    }
}
