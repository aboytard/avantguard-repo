using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup.SharedData.Communication;
using CommunicationService.Configuration;
using CommunicationServiceTests.TestClasses;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationServiceTests
{
    [TestFixture]
    internal class CommunicationTests
    {
        private static readonly string testListeningUrl = "ws://127.0.0.1:12345";
        public static readonly string TestReceiverKey = "test";

        TestCommunicationService service;
        ClientWebSocket client;

        [SetUp]
        public async Task Setup()
        {

            var config = new MainConfiguration
            {
                ListeningUrl = testListeningUrl,
                ReceiverKeys = new List<string> { TestReceiverKey }
            };
            service = new TestCommunicationService(new ServiceContext("Test"));
            service.SetConfiguration(new ServiceConfiguration(null, JObject.FromObject(config)));

            client = new ClientWebSocket();
            await client.ConnectAsync(new Uri(testListeningUrl), CancellationToken.None);
        }

        [TearDown]
        public void Dispose()
        {
            client.Dispose();
            service.Dispose();
        }

        public static IEnumerable<TestCaseData> FrontEndEventMessages()
        {
            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test Broadcast event"
                    }
                },
                true);

            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test message to test service",
                        Receivers = new[] { TestReceiverKey }
                    }
                },
                true);

            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test message to someone else",
                        Receivers = new[] { "operator" }
                    }
                },
                false);
        }

        [TestCaseSource(nameof(FrontEndEventMessages))]
        public async Task SendFrontEndEventMessageTest(EventMessage messageToSend, bool backendMessagesExpected)
        {
            await SendWebSocketMessageAsync(client, messageToSend);

            Assert.True(WaitForResults(service, 1));
            Assert.AreEqual(messageToSend.Header.Sender, service.ReceivedMessages.First().Header.Sender);
            Assert.AreEqual(messageToSend.Header.Subject, service.ReceivedMessages.First().Header.Subject);

            Assert.True(service.SentByBEMessages.Count == (backendMessagesExpected ? 1 : 0));
            if (backendMessagesExpected)
            {
                Assert.AreEqual(messageToSend.Header.Sender, service.ReceivedMessages.First().Header.Sender);
                Assert.AreEqual(messageToSend.Header.Subject, service.ReceivedMessages.First().Header.Subject);
            } 
        }

        public static IEnumerable<TestCaseData> FrontEndRequestMessages()
        {
            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test request with multiple receivers"
                    },
                    Reference = "123"
                },
                false
            );
            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test request with non existing receiver",
                        Receivers = new[] { "operator" }
                    },
                    Reference = "123"
                },
                false);
            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = MessageReceivers.FrontEnd,
                        Subject = "Test request",
                        Receivers = new[] { TestReceiverKey }
                    },
                    Reference = "123"
                },
                true);
        }
           

        [TestCaseSource(nameof(FrontEndRequestMessages))]
        public async Task SendFrontEndRequestMessageTest(EventMessage messageToSend, 
            bool backendMessagesExpected)
        {
            await SendWebSocketMessageAsync(client, messageToSend);
            var reply = await ReceiveAsync(client, backendMessagesExpected);

            Assert.True(WaitForResults(service, 1));
            Assert.AreEqual(messageToSend.Header.Sender, service.ReceivedMessages.First().Header.Sender);
            Assert.AreEqual(messageToSend.Header.Subject, service.ReceivedMessages.First().Header.Subject);

            if (!backendMessagesExpected)
                return;

            Assert.NotNull(reply);
            Assert.True(service.ReceivedByBERequests.Count == 1);

            Assert.IsTrue(reply.Header.Sender == messageToSend.Header.Receivers.First());
            Assert.IsTrue(reply.Header.Subject == messageToSend.Header.Subject);
            Assert.IsTrue(reply.Reference == messageToSend.Reference);
        }

        public static IEnumerable<TestCaseData> BackendEventMessages()
        {
            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = TestReceiverKey,
                        Subject = "Test message from backend to frontend",
                        Receivers = new[] { MessageReceivers.FrontEnd }
                    }
                },
                true,
                false);

            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = TestReceiverKey,
                        Subject = "Test message from backend to non existing  backend",
                        Receivers = new[] { "operator" }
                    }
                },
                false,
                false);

            yield return new TestCaseData(
                new EventMessage
                {
                    Header = new MessageHeader
                    {
                        Sender = TestReceiverKey,
                        Subject = "Test message from backend to myself",
                        Receivers = new[] { TestReceiverKey }
                    }
                },
                false,
                false);
        }

        [TestCaseSource(nameof(BackendEventMessages))]
        public async Task SendBackEndEventMessageTest(EventMessage messageToSend,
            bool frontendMessagesExpected, bool backendMessagesExpected)
        {
            await service.CommunicationStub.SimulateBackendEventReceived(messageToSend);
            var reply = await ReceiveAsync(client, frontendMessagesExpected);

            if (frontendMessagesExpected)
            {
                Assert.NotNull(reply);
            }
            else
            {
                Assert.Null(reply);
            }

            Assert.AreEqual(1, service.ReceivedMessages.Count);

            if (backendMessagesExpected)
            {
                Assert.AreEqual(1, service.SentByBEMessages.Count);
                Assert.AreEqual(messageToSend.Header.Sender, service.SentByBEMessages.First().Header.Sender);
                Assert.AreEqual(messageToSend.Header.Subject, service.SentByBEMessages.First().Header.Subject);
            }
            else
            {
                Assert.AreEqual(0, service.SentByBEMessages.Count);
            }
        }

        private static async Task SendWebSocketMessageAsync(ClientWebSocket client, EventMessage message)
        {
            await client.SendAsync(
                new ArraySegment<byte>(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(message))),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }

        private static async Task<EventMessage> ReceiveAsync(ClientWebSocket client, bool shouldWait)
        {
            byte[] buffer = new byte[1024];
            if (shouldWait)
            {
                var result = await client.ReceiveAsync(buffer, CancellationToken.None);
                var replyString = Encoding.ASCII.GetString(buffer, 0, result.Count);
                return JsonConvert.DeserializeObject<EventMessage>(replyString);
            }

            return null;
        }

        private bool WaitForResults(TestCommunicationService service, int expectedNumberOfResults)
        {
            return WaitFor(() =>
            {
                return expectedNumberOfResults == service.ReceivedMessages.Count;
            }, 500);
        }

        private bool WaitFor(Func<bool> f, int maxMsToWait)
        {
            for (int i = 0; i < maxMsToWait; i += 50)
            {
                Thread.Sleep(50);
                if (f())
                {
                    return true;
                }
            }
            return false;
        }
    }
}
