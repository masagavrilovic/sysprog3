using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text;
using System.Threading.Tasks;
using Akka.Actor;
using Newtonsoft.Json.Linq;
using sysprog3.Actors;
using sysprog3.Models;

namespace sysprog3
{
    public class OpenMeteoService
    {
        private const string BaseUrl = "https://air-quality-api.open-meteo.com/v1/air-quality";
        private readonly HttpClient _httpClient = new();
        private readonly IActorRef _coordinator;

        public OpenMeteoService(IActorRef coordinator)
        {
            _coordinator = coordinator;
        }
        public IObservable<List<AirQualitySample>> GetAirQualityData(string locationKey, double lat, double lon, DateTime start, DateTime end)
        {
            return Observable
                .Interval(TimeSpan.FromMinutes(15))
                .StartWith(0)
                .SelectMany(_ => FetchAirQuality(lat, lon, start, end)
                    .SubscribeOn(NewThreadScheduler.Default))
                .Where(list => list.Count > 0)
                .ObserveOn(TaskPoolScheduler.Default);
        }

        private IObservable<List<AirQualitySample>> FetchAirQuality(double lat, double lon, DateTime start, DateTime end)
        {
            return Observable.FromAsync(async () =>
            {
                string url = string.Format(System.Globalization.CultureInfo.InvariantCulture,"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={0}&longitude={1}&hourly=pm10,pm2_5,carbon_monoxide,nitrogen_dioxide&start_date={2:yyyy-MM-dd}&end_date={3:yyyy-MM-dd}",lat, lon, start, end);
                var response = await _httpClient.GetStringAsync(url);


                var token = JToken.Parse(response);

                var json = (JObject)token;
                var hourly = json["hourly"];

                var samples = new List<AirQualitySample>();

                var times = hourly["time"].ToObject<List<DateTime>>();
                var pm10 = hourly["pm10"].ToObject<List<double?>>();
                var pm25 = hourly["pm2_5"].ToObject<List<double?>>(); 
                var co = hourly["carbon_monoxide"].ToObject<List<double?>>();
                var no2 = hourly["nitrogen_dioxide"].ToObject<List<double?>>();

                for (int i = 0; i < times.Count; i++)
                {
                    samples.Add(new AirQualitySample
                    {
                        Timestamp = times[i],
                        Pm10 = pm10[i],
                        Pm25 = pm25[i],
                        CO = co[i],
                        NO2 = no2[i]
                    });
                }
                return samples;


            });
        }
    }
}
