using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniTemplateEngine;

namespace Tests
{
    [TestClass]
    public class TemplateTests
    {
        private HtmlTemplateRenderer renderer = null!;

        [TestInitialize]
        public void Setup()
        {
            renderer = new HtmlTemplateRenderer();
        }

        [TestMethod]
        public void Render_ShouldReplaceVariables()
        {
            var model = new { Name = "Мир", Age = 25 };
            string template = "<h1>Привет, ${Name}! Тебе ${Age} лет.</h1>";
            string result = renderer.RenderFromString(template, model);
            Assert.AreEqual("<h1>Привет, Мир! Тебе 25 лет.</h1>", result);
        }

        [TestMethod]
        public void Render_ShouldHandleNestedProperties()
        {
            var model = new { User = new { Profile = new { Name = "Alex" } } };
            string template = "Пользователь: ${User.Profile.Name}";
            string result = renderer.RenderFromString(template, model);
            Assert.AreEqual("Пользователь: Alex", result);
        }

        [TestMethod]
        public void Render_ShouldHandleForeachLoop()
        {
            var items = new[] { "Яблоко", "Банан", "Апельсин" };
            var model = new { Items = items };
            string template = "<ul>$foreach(var i in Items)<li>${i}</li>$endforeach</ul>";
            string result = renderer.RenderFromString(template, model);
            Assert.AreEqual("<ul><li>Яблоко</li><li>Банан</li><li>Апельсин</li></ul>", result);
        }

        [TestMethod]
        public void Render_ShouldHandleIfCondition()
        {
            string template = "$if(IsAdmin)Админ$elseПользователь$endif";

            string resultTrue = renderer.RenderFromString(template, new { IsAdmin = true });
            string resultFalse = renderer.RenderFromString(template, new { IsAdmin = false });

            Assert.AreEqual("Админ", resultTrue);
            Assert.AreEqual("Пользователь", resultFalse);
        }

        [TestMethod]
        public void Render_EmptyTemplate_ShouldReturnEmptyString()
        {
            string result = renderer.RenderFromString("", new { Name = "Test" });
            Assert.AreEqual("", result);
        }
    }
}

