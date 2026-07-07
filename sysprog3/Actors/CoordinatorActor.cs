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
    public class CoordinatorActor : ReceiveActor
    {
        private readonly Dictionary<string, IActorRef> _actors = new();
        private OpenMeteoService _service;
        private readonly Dictionary<string, IDisposable> _subscriptions = new();
        public CoordinatorActor()
        {
            Receive<SetService>(msg =>
            {
                _service = msg.Service;
            });

            Receive<ProcessAirQualityData>(msg =>
            {
                var actor = GetOrCreateLocationActor(msg.Location);
                actor.Forward(msg);
            });

            Receive<GetAirQualityData>(msg =>
            {
                if (_actors.ContainsKey(msg.Location))
                {
                    _actors[msg.Location].Forward(msg);
                    return;
                }

                var actor = GetOrCreateLocationActor(msg.Location);
                var originalSender = Sender;
                var self = Self;
                Console.WriteLine($"Nova lokacija zatrazena: {msg.Location}.");

                bool isFirst = true;
                var sub = _service.GetAirQualityData(msg.Location, msg.Latitude, msg.Longitude, msg.FromDate, msg.ToDate)
                    .Subscribe(data =>
                    {
                        foreach (var sample in data)
                        {
                            var jObject = JObject.FromObject(sample);
                            actor.Tell(new ProcessAirQualityData(msg.Location, jObject));
                        }
                        if (isFirst)
                        {
                            isFirst = false;
                            self.Tell(new LocationDataReady(msg.Location, data, msg, originalSender));
                        }
                    },
                    ex => self.Tell(new LocationDataReady(msg.Location, new List<AirQualitySample>(), msg, originalSender)));

                _subscriptions[msg.Location] = sub;
            });

            Receive<LocationDataReady>(msg =>
            {
                var actor = _actors[msg.Location];
                actor.Tell(msg.OriginalRequest, msg.OriginalSender);
            });
        }
        private IActorRef GetOrCreateLocationActor(string locationKey)
        {
            if (!_actors.TryGetValue(locationKey, out var actor))
            {
                Console.WriteLine($"Kreiram novog aktora za: {locationKey}");
                actor = Context.ActorOf(LocationActor.Props(locationKey), $"location-{locationKey}");
                _actors[locationKey] = actor;
            }
            return actor;
        }

        protected override void PreStart() => Console.WriteLine("CoordinatorActor pokrenut.");

        protected override void PostStop()
        {
            foreach (var sub in _subscriptions.Values) sub.Dispose();
            base.PostStop();
        }
        public static Props Props() => Akka.Actor.Props.Create<CoordinatorActor>();
    }
}
