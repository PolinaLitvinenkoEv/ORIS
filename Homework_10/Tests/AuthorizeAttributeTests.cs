using System;
using System.Reflection;
using MyHttpServer;
using MyHttpServer.Attributes;
using MyHttpServer.Services.Authentication;

namespace Tests
{
    [TestClass]
    public class AuthorizeAttributeTests
    {
        private class NoAuthController
        {
            public void Open() { }
        }

        private class MethodAuthController
        {
            [Authorize]
            public void Protected() { }
        }

        [Authorize]
        private class ClassAuthController
        {
            public void Protected() { }
        }

        private static MethodInfo GetMethod(Type type, string name)
            => type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance)!;

        [TestMethod]
        public void RequiresAuthorization_NoAttribute_ReturnsFalse()
        {
            var method = GetMethod(typeof(NoAuthController), nameof(NoAuthController.Open));

            Assert.IsFalse(
                AttributeRouter.RequiresAuthorization(typeof(NoAuthController), method));
        }

        [TestMethod]
        public void RequiresAuthorization_MethodAttribute_ReturnsTrue()
        {
            var method = GetMethod(typeof(MethodAuthController), nameof(MethodAuthController.Protected));

            Assert.IsTrue(
                AttributeRouter.RequiresAuthorization(typeof(MethodAuthController), method));
        }

        [TestMethod]
        public void RequiresAuthorization_ClassAttribute_ReturnsTrue()
        {
            var method = GetMethod(typeof(ClassAuthController), nameof(ClassAuthController.Protected));

            Assert.IsTrue(
                AttributeRouter.RequiresAuthorization(typeof(ClassAuthController), method));
        }

        [TestMethod]
        public void IsAuthorized_NoAttribute_ReturnsTrue()
        {
            var svc = new UserSessionService();
            var router = new AttributeRouter(svc);
            var method = GetMethod(typeof(NoAuthController), nameof(NoAuthController.Open));

            // Без атрибута контекст не нужен — он не будет разыменован.
            Assert.IsTrue(router.IsAuthorized(null!, typeof(NoAuthController), method));
        }
    }
}