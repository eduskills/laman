using RamanSpectrometer.Api.Lib;

namespace RamanSpectrometer.Api.Models
{
    public class MeasurementRequest
    {
        public string FileName { get; set; }

        public bool OpenShutter { get; set; } = true;
    }
}
