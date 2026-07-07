using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sysprog3.Models
{
    public class AirQualitySample
    {
        public DateTime Timestamp { get; set; }
        public double? Pm10 { get; set; }
        public double? Pm25 { get; set; }
        public double? CO { get; set; }
        public double? NO2 { get; set; }
    }

    public class AirQualitySummary
    {
        public double? AvgPm10 { get; set; }
        public double? AvgPm25 { get; set; }
        public double? AvgCO { get; set; }
        public double? AvgNO2 { get; set; }
        public int SampleCount { get; set; }

        public static AirQualitySummary FromMeasurements(List<AirQualitySample> data)
        {
            double? Avg(Func<AirQualitySample, double?> sel)
            {
                var vals = data.Select(sel).Where(v => v.HasValue).Select(v => v!.Value).ToList();
                return vals.Count > 0 ? vals.Average() : (double?)null;
            }

            return new AirQualitySummary
            {
                AvgPm10 = Avg(m => m.Pm10),
                AvgPm25 = Avg(m => m.Pm25),
                AvgCO = Avg(m => m.CO),
                AvgNO2 = Avg(m => m.NO2),
                SampleCount = data.Count
            };
        }

    }
}
