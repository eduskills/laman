// @Author : wujianming
// @Email : wujianming@ustc-csii.cn
// @Date : 2026-12-14 15:26:04
// @Description : 设备发现接口及操作异常的控制台日志。
using RamanSpectrometer.Api.Lib;
using System;
using System.Net;
using System.Web.Http;

namespace RamanSpectrometer.Api.Controllers
{
    /// <summary>
    /// 设备控制器，提供设备发现和枚举的Web API接口
    /// </summary>
    public class DeviceController : ApiController
    {
        /// <summary>
        /// 设备管理器实例
        /// </summary>
        private static readonly DeviceManager _deviceManager = new DeviceManager();

        /// <summary>
        /// 加载设备浏览器
        /// </summary>
        /// <returns>加载结果</returns>
        [HttpGet]
        [Route("api/devices/load")]
        public IHttpActionResult LoadDevices()
        {
            try
            {
                _deviceManager.Load();
                return Ok(new { Success = true, Message = "设备浏览器加载成功" });
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取可用的单色仪设备列表
        /// </summary>
        /// <returns>单色仪设备列表</returns>
        [HttpGet]
        [Route("api/devices/monos")]
        public IHttpActionResult GetMonos()
        {
            try
            {
                var monos = _deviceManager.GetAvailableMonos();
                return Ok(monos);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }

        /// <summary>
        /// 获取可用的CCD设备列表
        /// </summary>
        /// <returns>CCD设备列表</returns>
        [HttpGet]
        [Route("api/devices/ccds")]
        public IHttpActionResult GetCCDs()
        {
            try
            {
                var ccds = _deviceManager.GetAvailableCCDs();
                return Ok(ccds);
            }
            catch (Exception ex)
            {
                ConsoleLog.Error(ex);
                return Content(HttpStatusCode.InternalServerError, new { Message = ex.Message });
            }
        }
    }
}
