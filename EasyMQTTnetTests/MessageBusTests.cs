using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Concurrent;
using System.Threading;

namespace EasyMQTTnet.Tests
{
    [TestClass()]
    public class MessageBusTests
    {
        class MyMessage
        {
            public string Text { get; set; }
        }

        class MyNextMessage
        {
            public string Text { get; set; }
        }

        private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(5);

        [TestMethod()]
        public void MessageBusTest()
        {
            using var target = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);
            Assert.IsNotNull(target);
            Assert.IsTrue(target.IsConnected, "Connection to MQTT broker fails.");
        }

        [TestMethod()]
        [DataRow("server=127.0.0.1;port={0}")]
        [DataRow("server=127.0.0.1,port={0}")]
        [DataRow("server=127.0.0.1, port={0}")]
        [DataRow("server = 127.0.0.1 ; port = {0}")]
        public void ConnectionStringFormatsTest(string format)
        {
            // The broker does not run on the default port 1883, so this only
            // connects if the port from the connection string is honored.
            using var target = EasyMqttFactory.CreateBus(string.Format(format, TestBroker.Port));
            Assert.IsTrue(target.IsConnected, $"Connection fails for '{format}'.");
        }

        [TestMethod()]
        public void PublishTest()
        {
            using var target = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);
            Assert.IsTrue(target.IsConnected, "Connection to MQTT broker fails.");

            var message = new MyMessage() { Text = "Hello Message!" };
            var actual = target.Publish(message);
            Assert.IsTrue(actual, "Publishing message fails.");
        }

        [TestMethod()]
        public void SubscribeTest()
        {
            var receivedEvents = new BlockingCollection<string>();

            using var target = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);
            Assert.IsTrue(target.IsConnected, "Connection to MQTT broker fails.");

            target.Subscribe<MyMessage>(msg => receivedEvents.Add(msg.Text));
            target.Subscribe<MyNextMessage>(msg => receivedEvents.Add(msg.Text));

            target.Publish(new MyMessage() { Text = "Hello first Message!" });
            Assert.IsTrue(receivedEvents.TryTake(out var first, ReceiveTimeout), "First message not received.");

            target.Publish(new MyNextMessage() { Text = "Hello second Message!" });
            Assert.IsTrue(receivedEvents.TryTake(out var second, ReceiveTimeout), "Second message not received.");

            Assert.AreEqual("Hello first Message!", first);
            Assert.AreEqual("Hello second Message!", second);
            Assert.IsFalse(receivedEvents.TryTake(out _, TimeSpan.FromMilliseconds(200)), "Unexpected extra message.");
        }

        [TestMethod()]
        public void SubscribeFromOtherBusTest()
        {
            var receivedEvents = new BlockingCollection<string>();

            using var publisher = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);
            using var subscriber = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);

            subscriber.Subscribe<MyMessage>(msg => receivedEvents.Add(msg.Text));
            publisher.Publish(new MyMessage() { Text = "Across buses" });

            Assert.IsTrue(receivedEvents.TryTake(out var received, ReceiveTimeout), "Message not received.");
            Assert.AreEqual("Across buses", received);
        }

        [TestMethod()]
        public void OnlySubscribedTypeIsDeliveredTest()
        {
            var receivedEvents = new BlockingCollection<string>();

            using var target = EasyMqttFactory.CreateBus(TestBroker.ConnectionString);
            target.Subscribe<MyMessage>(msg => receivedEvents.Add(msg.Text));

            target.Publish(new MyNextMessage() { Text = "not subscribed" });
            target.Publish(new MyMessage() { Text = "subscribed" });

            Assert.IsTrue(receivedEvents.TryTake(out var received, ReceiveTimeout), "Message not received.");
            Assert.AreEqual("subscribed", received);
            Assert.IsFalse(receivedEvents.TryTake(out _, TimeSpan.FromMilliseconds(200)), "Unsubscribed type was delivered.");
        }

        [TestMethod()]
        public void NotConnectedTest()
        {
            // Nothing listens on this port, so the connect fails.
            using var target = EasyMqttFactory.CreateBus($"server=127.0.0.1;port={TestBroker.GetFreeTcpPort()}");

            Assert.IsFalse(target.IsConnected);
            Assert.IsFalse(target.Publish(new MyMessage() { Text = "lost" }));
            target.Subscribe<MyMessage>(_ => { }); // must not throw
        }
    }
}
