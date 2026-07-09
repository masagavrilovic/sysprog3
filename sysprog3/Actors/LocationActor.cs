using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Akka.Actor;
using Akka.Dispatch;
using Akka.Event;
using Newtonsoft.Json.Linq;
using sysprog3.Models;

namespace sysprog3.Actors
{
    public class LocationActor : ReceiveActor
    {
        private readonly string _locationKey;
        private readonly Dictionary<DateTime, AirQualitySample> _series = new();

        public LocationActor(string locationKey)
        {
            _locationKey = locationKey;

            Receive<ProcessAirQualityData>(msg =>
            {
                _series[msg.Data.Timestamp] = msg.Data;
            });
            Receive<GetAirQualityData>(msg =>
            {
                var filteredData = _series.Values
                .Where(r => r.Timestamp >= msg.FromDate && r.Timestamp <= msg.ToDate)
                .ToList();

                var summary = AirQualitySummary.FromMeasurements(filteredData);

                var report = new AirQualityReport(summary);

                Sender.Tell(report);
            });
        }

        protected override void PreStart() => Console.WriteLine($"LocationActor started");
        protected override void PostStop() => Console.WriteLine($"LocationActor stopped");

        public static Props Props(string locationKey)  => Akka.Actor.Props.Create(() => new LocationActor(locationKey));
    }
}
