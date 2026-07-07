using Akka.Actor;
using sysprog3.Actors;
using sysprog3.Server;
using sysprog3;

string hoconConfig = @"
    akka.actor.deployment {
        /coordinator {
            dispatcher = my-dispatcher
        }
    }
    my-dispatcher {
        type = Dispatcher
        executor = fork-join-executor
        fork-join-executor {
            parallelism-min = 2
            parallelism-max = 8
        }
        throughput = 100
    }";

var config = Akka.Configuration.ConfigurationFactory.ParseString(hoconConfig);
using var system = ActorSystem.Create("AirQualitySystem", config);

var coordinator = system.ActorOf(CoordinatorActor.Props(), "coordinator");
var service = new OpenMeteoService(coordinator);
coordinator.Tell(new SetService(service));

var server = new WebServer("http://localhost:5000/", coordinator);

try
{
    await server.StartAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Greska: {ex.Message}");
}
finally
{
    await system.Terminate();
}