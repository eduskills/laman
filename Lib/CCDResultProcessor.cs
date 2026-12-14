using JYSYSTEMLIBLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RamanSpectrometer.Api.Lib
{
    /// <summary>
    /// CCD测试结果处理类，用于处理和保存CCD测试结果数据
    /// </summary>
    public class CCDResultProcessor
    {
        /// <summary>
        /// 处理CCD测试结果
        /// </summary>
        /// <param name="resultObject">CCD测试结果对象</param>
        /// <returns>处理后的数据</returns>
        public CCDResultData ProcessResult(IJYResultsObject resultObject)
        {
            if (resultObject == null)
            {
                return null;
            }

            try
            {
                // 创建结果数据对象
                CCDResultData resultData = new CCDResultData();

                // 尝试将结果对象转换为IJYResultsObject接口
                IJYResultsObject resultsObject = resultObject;

                // 获取结果描述信息
                resultData.Description = GetResultDescription(resultsObject);

                // 获取数据对象
                IJYDataObject dataObject = GetDataObject(resultsObject);
                if (dataObject != null)
                {
                    // 获取数据维度
                    int dimensions = GetDataDimensions(dataObject);

                    // 根据维度处理数据
                    if (dimensions == 1)
                    {
                        // 处理一维数据（光谱数据）
                        ProcessSpectralData(dataObject, resultData);
                    }
                    else if (dimensions == 2)
                    {
                        // 处理二维数据（图像数据）
                        ProcessImageData(dataObject, resultData);
                    }
                }

                return resultData;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理CCD测试结果失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 获取结果描述信息
        /// </summary>
        /// <param name="resultsObject">结果对象</param>
        /// <returns>描述信息</returns>
        private string GetResultDescription(IJYResultsObject resultsObject)
        {
            try
            {
                return resultsObject.Description;
            }
            catch
            {
                return "未知结果";
            }
        }

        /// <summary>
        /// 获取数据对象
        /// </summary>
        /// <param name="resultsObject">结果对象</param>
        /// <returns>数据对象</returns>
        private IJYDataObject GetDataObject(IJYResultsObject resultsObject)
        {
            try
            {
                // 尝试获取第一个数据对象
                return resultsObject.GetFirstDataObject();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 获取数据维度
        /// </summary>
        /// <param name="dataObject">数据对象</param>
        /// <returns>数据维度</returns>
        private int GetDataDimensions(IJYDataObject dataObject)
        {
            try
            {
                return dataObject.Dimensions;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 处理光谱数据（一维数据）
        /// </summary>
        /// <param name="dataObject">数据对象</param>
        /// <param name="resultData">结果数据</param>
        private void ProcessSpectralData(dynamic dataObject, CCDResultData resultData)
        {
            try
            {
                // 获取数据点数
                int dataPoints = dataObject.GetDimension(1);

                // 获取X轴（波长）
                dynamic xAxis = dataObject.GetAxis(1);
                double[] wavelengths = new double[dataPoints];
                for (int i = 0; i < dataPoints; i++)
                {
                    wavelengths[i] = xAxis.GetValue(i + 1);
                }

                // 获取Y轴（强度）
                double[] intensities = new double[dataPoints];
                for (int i = 0; i < dataPoints; i++)
                {
                    intensities[i] = dataObject.GetValue(i + 1);
                }

                // 设置结果数据
                resultData.DataType = CCDDataType.Spectral;
                resultData.XAxisName = GetAxisName(xAxis);
                resultData.XAxisUnit = GetAxisUnit(xAxis);
                resultData.YAxisName = "强度";
                resultData.YAxisUnit = "计数";
                resultData.XValues = wavelengths;
                resultData.YValues = intensities;
                resultData.DataPoints = dataPoints;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理光谱数据失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 处理图像数据（二维数据）
        /// </summary>
        /// <param name="dataObject">数据对象</param>
        /// <param name="resultData">结果数据</param>
        private void ProcessImageData(dynamic dataObject, CCDResultData resultData)
        {
            try
            {
                // 获取图像尺寸
                int width = dataObject.GetDimension(1);
                int height = dataObject.GetDimension(2);

                // 获取X轴和Y轴
                dynamic xAxis = dataObject.GetAxis(1);
                dynamic yAxis = dataObject.GetAxis(2);

                // 创建图像数据数组
                double[,] imageData = new double[width, height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        imageData[x, y] = dataObject.GetValue(x + 1, y + 1);
                    }
                }

                // 设置结果数据
                resultData.DataType = CCDDataType.Image;
                resultData.XAxisName = GetAxisName(xAxis);
                resultData.XAxisUnit = GetAxisUnit(xAxis);
                resultData.YAxisName = GetAxisName(yAxis);
                resultData.YAxisUnit = GetAxisUnit(yAxis);
                resultData.ImageWidth = width;
                resultData.ImageHeight = height;
                resultData.ImageData = imageData;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理图像数据失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取轴名称
        /// </summary>
        /// <param name="axis">轴对象</param>
        /// <returns>轴名称</returns>
        private string GetAxisName(dynamic axis)
        {
            try
            {
                return axis.Name;
            }
            catch
            {
                return "未知";
            }
        }

        /// <summary>
        /// 获取轴单位
        /// </summary>
        /// <param name="axis">轴对象</param>
        /// <returns>轴单位</returns>
        private string GetAxisUnit(dynamic axis)
        {
            try
            {
                return axis.Unit;
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 保存结果数据到文件
        /// </summary>
        /// <param name="resultData">结果数据</param>
        /// <param name="fileName">文件名</param>
        /// <param name="resultsPath">保存路径</param>
        /// <returns>完整的文件路径</returns>
        public string SaveResultToFile(CCDResultData resultData, string fileName, string resultsPath)
        {
            if (resultData == null)
            {
                throw new ArgumentNullException(nameof(resultData), "Result data cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                fileName = $"CCD_Result_{timestamp}.csv";
            }
            else if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".csv";
            }

            string fullPath = Path.Combine(resultsPath, Path.GetFileName(fileName));

            try
            {
                if (resultData.DataType == CCDDataType.Spectral)
                {
                    SaveSpectralDataToCsv(resultData, fullPath);
                }
                else if (resultData.DataType == CCDDataType.Image)
                {
                    SaveImageDataToCsv(resultData, fullPath);
                }
                else
                {
                    throw new InvalidOperationException("Cannot save result with unknown data type.");
                }

                return fullPath;
            }
            catch (Exception ex)
            {
                throw new IOException($"Failed to save result file to '{fullPath}'.", ex);
            }
        }

        /// <summary>
        /// 保存光谱数据到CSV文件
        /// </summary>
        /// <param name="resultData">结果数据</param>
        /// <param name="filePath">文件路径</param>
        private void SaveSpectralDataToCsv(CCDResultData resultData, string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                // 写入文件头
                writer.WriteLine($"# {resultData.Description}");
                writer.WriteLine($"# 数据类型: 光谱数据");
                writer.WriteLine($"# 数据点数: {resultData.DataPoints}");
                writer.WriteLine($"# 日期时间: {DateTime.Now}");
                writer.WriteLine($"{resultData.XAxisName} ({resultData.XAxisUnit}),{resultData.YAxisName} ({resultData.YAxisUnit})");

                // 写入数据
                for (int i = 0; i < resultData.DataPoints; i++)
                {
                    writer.WriteLine($"{resultData.XValues[i]},{resultData.YValues[i]}");
                }
            }
        }

        /// <summary>
        /// 保存图像数据到CSV文件
        /// </summary>
        /// <param name="resultData">结果数据</param>
        /// <param name="filePath">文件路径</param>
        private void SaveImageDataToCsv(CCDResultData resultData, string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                // 写入文件头
                writer.WriteLine($"# {resultData.Description}");
                writer.WriteLine($"# 数据类型: 图像数据");
                writer.WriteLine($"# 图像尺寸: {resultData.ImageWidth} x {resultData.ImageHeight}");
                writer.WriteLine($"# 日期时间: {DateTime.Now}");

                // 写入数据
                for (int y = 0; y < resultData.ImageHeight; y++)
                {
                    List<string> row = new List<string>();
                    for (int x = 0; x < resultData.ImageWidth; x++)
                    {
                        row.Add(resultData.ImageData[x, y].ToString());
                    }
                    writer.WriteLine(string.Join(",", row));
                }
            }
        }
    }

    /// <summary>
    /// CCD数据类型枚举
    /// </summary>
    public enum CCDDataType
    {
        /// <summary>
        /// 图像数据（二维）
        /// </summary>
        Image = 0,

        /// <summary>
        /// 光谱数据（一维）
        /// </summary>
        Spectral = 1,

        /// <summary>
        /// 未知类型
        /// </summary>
        Unknown = 2
    }

    /// <summary>
    /// CCD结果数据类
    /// </summary>
    public class CCDResultData
    {
        /// <summary>
        /// 数据类型
        /// </summary>
        public CCDDataType DataType { get; set; } = CCDDataType.Unknown;

        /// <summary>
        /// 结果描述
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// X轴名称
        /// </summary>
        public string XAxisName { get; set; } = string.Empty;

        /// <summary>
        /// X轴单位
        /// </summary>
        public string XAxisUnit { get; set; } = string.Empty;

        /// <summary>
        /// Y轴名称
        /// </summary>
        public string YAxisName { get; set; } = string.Empty;

        /// <summary>
        /// Y轴单位
        /// </summary>
        public string YAxisUnit { get; set; } = string.Empty;

        /// <summary>
        /// 数据点数（用于光谱数据）
        /// </summary>
        public int DataPoints { get; set; } = 0;

        /// <summary>
        /// X值数组（用于光谱数据）
        /// </summary>
        public double[] XValues { get; set; } = null;

        /// <summary>
        /// Y值数组（用于光谱数据）
        /// </summary>
        public double[] YValues { get; set; } = null;

        /// <summary>
        /// 图像宽度（用于图像数据）
        /// </summary>
        public int ImageWidth { get; set; } = 0;

        /// <summary>
        /// 图像高度（用于图像数据）
        /// </summary>
        public int ImageHeight { get; set; } = 0;

        /// <summary>
        /// 图像数据（用于图像数据）
        /// </summary>
        public double[,] ImageData { get; set; } = null;
    }
}