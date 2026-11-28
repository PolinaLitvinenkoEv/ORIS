using System;
using System.Collections.Generic;
using System.Threading;
using MyHttpServer.Services.Authentication;

namespace Tests
{
    [TestClass]
    public class UserSessionServiceTests
    {
        [TestMethod]
        public void CreateSession_ReturnsNonEmptyId()
        {
            var svc = new UserSessionService();

            string id = svc.CreateSession(1);

            Assert.IsFalse(string.IsNullOrWhiteSpace(id));
        }

        [TestMethod]
        public void GetUserId_ValidSession_ReturnsUserId()
        {
            var svc = new UserSessionService();
            string id = svc.CreateSession(42);

            int? userId = svc.GetUserId(id);

            Assert.AreEqual(42, userId);
        }

        [TestMethod]
        public void GetUserId_MissingSessionId_ReturnsNull()
        {
            var svc = new UserSessionService();

            Assert.IsNull(svc.GetUserId(null));
            Assert.IsNull(svc.GetUserId(""));
            Assert.IsNull(svc.GetUserId("   "));
            Assert.IsNull(svc.GetUserId("unknown"));
        }

        [TestMethod]
        public void GetUserId_ExpiredSession_ReturnsNull()
        {
            var svc = new UserSessionService(TimeSpan.FromMilliseconds(1));
            string id = svc.CreateSession(1);

            Thread.Sleep(50);

            Assert.IsNull(svc.GetUserId(id));
        }

        [TestMethod]
        public void RemoveSession_ThenGetUserId_ReturnsNull()
        {
            var svc = new UserSessionService();
            string id = svc.CreateSession(7);

            svc.RemoveSession(id);

            Assert.IsNull(svc.GetUserId(id));
        }

        [TestMethod]
        public void RemoveSession_NullOrEmpty_DoesNotThrow()
        {
            var svc = new UserSessionService();

            svc.RemoveSession(null);
            svc.RemoveSession("");
            svc.RemoveSession("unknown");
        }

        [TestMethod]
        public void CreateSession_ProducesUniqueIds()
        {
            var svc = new UserSessionService();
            var ids = new HashSet<string>();

            for (int i = 0; i < 1000; i++)
                ids.Add(svc.CreateSession(i));

            Assert.AreEqual(1000, ids.Count);
        }
    }
}