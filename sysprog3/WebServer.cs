using System.Globalization;
using System.Net;
using System.Text;
using Akka.Actor;
using Newtonsoft.Json;
using sysprog3.Actors;

namespace sysprog3.Server
{
    public class WebServer
    {
        private readonly HttpListener _listener = new();
        private readonly IActorRef _coordinator;

        public WebServer(string prefix, IActorRef coordinator)
        {
            _coordinator = coordinator;
            _listener.Prefixes.Add(prefix);
        }

        public async Task StartAsync()
        {
            _listener.Start();
            Console.WriteLine($"[Server] Web server pokrenut na http://localhost:5000/");

            while (true)
            {
                var context = await _listener.GetContextAsync();
                _ = Task.Run(() => ProcessRequestAsync(context));
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            if (request.Url.AbsolutePath == "/favicon.ico")
            {
                response.StatusCode = 404;
                response.Close();
                return;
            }

            if (request.HttpMethod != "GET")
            {
                response.StatusCode = 405;
                response.Close();
                return;
            }

            var q = request.QueryString;
            string loc = q["loc"];
            if (!double.TryParse(q["lat"], NumberStyles.Any, CultureInfo.InvariantCulture, out double lat) ||
                !double.TryParse(q["lon"], NumberStyles.Any, CultureInfo.InvariantCulture, out double lon) ||
                string.IsNullOrEmpty(q["loc"]))
            {
                await WriteResponseAsync(response, "Nedostaju ili neispravni parametri (loc, lat, lon).", 400);
                return;
            }
            DateTime.TryParseExact(q["start"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime start);
            DateTime.TryParseExact(q["end"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime end);

            if (start == default || end == default)
            {
                await WriteResponseAsync(response, "Nedostaju ili pogresni parametri.", 400);
                return;
            }

            try
            {
                var result = await _coordinator.Ask<AirQualityReport>(
                    new GetAirQualityData(loc!, lat, lon, start, end),
                    TimeSpan.FromSeconds(30)
                );

                string jsonResponse = JsonConvert.SerializeObject(result, Formatting.Indented);
                await WriteResponseAsync(response, jsonResponse, 200, "application/json");
                Console.WriteLine($"[Server] Obradjen zahtev za {loc}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Server] GRESKA pri obradi zahteva za {loc}: {ex.Message}");
                await WriteResponseAsync(response, $"Greska: {ex.Message}", 500);
            }
        }

        private async Task WriteResponseAsync(HttpListenerResponse response, string body, int statusCode, string contentType = "text/plain")
        {
            response.StatusCode = statusCode;
            response.ContentType = $"{contentType}; charset=utf-8";
            var buffer = Encoding.UTF8.GetBytes(body);
            response.ContentLength64 = buffer.Length;
            await response.OutputStream.WriteAsync(buffer);
            response.OutputStream.Close();
        }
    }
}