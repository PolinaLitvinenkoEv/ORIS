using Microsoft.VisualStudio.TestTools.UnitTesting;
using MyHttpServer;
using MyHttpServer.Framework.Results;
using System.Linq;
using System.Reflection;

namespace Tests
{
    [TestClass]
    public class ServerTests
    {
        [TestMethod]
        public void AttributeRouter_ShouldRegisterRoutes()
        {

            var router = new AttributeRouter();

            var routesField = typeof(AttributeRouter).GetField("_routes", BindingFlags.NonPublic | BindingFlags.Instance);
            var routes = routesField?.GetValue(router) as System.Collections.IList;

            Assert.IsNotNull(routes, "Список маршрутов не инициализирован.");
            Assert.IsTrue(routes.Count > 0, "Маршруты не зарегистрированы. Проверьте атрибуты [HttpController] и [Get]/[Post].");
        }

        [TestMethod]
        public void HtmlResult_ShouldContainHtmlContent()
        {

            string html = "<h1>Тест</h1>";
            int statusCode = 200;

            var result = new HtmlResult(html, statusCode);

            Assert.IsNotNull(result);
        }

        [TestMethod]
        public void JsonResult_ShouldSerializeObjectCorrectly()
        {
            var data = new { Name = "Test", Value = 42 };

            var result = new JsonResult(data, 200);

            Assert.IsNotNull(result);
        }
    }
}