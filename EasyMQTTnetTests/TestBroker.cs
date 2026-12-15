using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MQTTnet.Server;

namespace EasyMQTTnet.Tests
{
    /// <summary>
    /// Starts an in-process MQTT broker (MQTTnet.Server) once per test run,
    /// so the tests need neither a public broker nor Docker.
    /// </summary>
    [TestClass]
    public static class TestBroker
    {
        private static MqttServer server;

        public static int Port { get; private set; }

        public static string ConnectionString => $"server=127.0.0.1;port={Port}";

        [AssemblyInitialize]
        public static async Task StartAsync(TestContext _)
        {
            Port = GetFreeTcpPort();

            var factory = new MqttServerFactory();
            var options = factory.CreateServerOptionsBuilder()
                .WithDefaultEndpoint()
                .WithDefaultEndpointBoundIPAddress(IPAddress.Loopback)
                .WithDefaultEndpointPort(Port)
                .Build();

            server = factory.CreateMqttServer(options);
            await server.StartAsync();
        }

        [AssemblyCleanup]
        public static async Task StopAsync()
        {
            if (server == null) return;
            await server.StopAsync();
            server.Dispose();
        }

        public static int GetFreeTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
