using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Akka.Actor;
using Newtonsoft.Json.Linq;
using sysprog3.Models;

namespace sysprog3.Actors
{
    public sealed class GetAirQualityData
    {
        public string Location { get; }
        public double Latitude { get; }
        public double Longitude { get; }
        public DateTime FromDate { get; }
        public DateTime ToDate { get; }

        public GetAirQualityData(string location, double latitude, double longitude, DateTime fromDate, DateTime toDate)
        {
            Location = location;
            Latitude = latitude;
            Longitude = longitude;
            FromDate = fromDate;
            ToDate = toDate;
        }
    }

    public sealed class ProcessAirQualityData
    {
        public string Location { get; }
        public JObject Data { get; }

        public ProcessAirQualityData(string location, JObject data)
        {
            Location = location;
            Data = data;
        }
    }


    public sealed class AirQualityReport
    {
        public AirQualitySummary Report { get; set; }

        public AirQualityReport(AirQualitySummary report)
        {
            Report = report;
        }
    }

    public sealed class SetService
    {
        public OpenMeteoService Service { get; }
        public SetService(OpenMeteoService service)
        {
            Service = service;
        }
    }

    public sealed class LocationDataReady
    {
        public string Location { get; }
        public List<AirQualitySample> Data { get; }
        public GetAirQualityData OriginalRequest { get; }
        public IActorRef OriginalSender { get; }

        public LocationDataReady(string location, List<AirQualitySample> data, GetAirQualityData originalRequest, IActorRef originalSender)
        {
            Location = location;
            Data = data;
            OriginalRequest = originalRequest;
            OriginalSender = originalSender;
        }
    }
}
