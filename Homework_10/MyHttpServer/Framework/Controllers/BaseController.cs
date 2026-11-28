using System.Net;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.Controllers
{
    public abstract class BaseController
    {
        /// <summary>
        /// Контекст текущего HTTP-запроса. Не является статическим.
        /// </summary>
        protected internal HttpListenerContext Context { get; private set; } = null!;

        /// <summary>
        /// Сервис пользовательских сеансов (общий для всех запросов).
        /// </summary>
        protected internal IUserSessionService SessionService { get; private set; } = null!;

        /// <summary>
        /// Инициализирует контроллер для текущего запроса.
        /// Вызывается обработчиком контроллеров перед вызовом метода действия.
        /// </summary>
        internal void SetContext(
            HttpListenerContext context,
            IUserSessionService sessionService)
        {
            Context = context;
            SessionService = sessionService;
        }

        /// <summary>Формирует HTML-результат.</summary>
        protected IHttpResult Html(string html, int statusCode = 200)
            => new HtmlResult(html, statusCode);

        /// <summary>Формирует JSON-результат.</summary>
        protected IHttpResult Json(object? data, int statusCode = 200)
            => new JsonResult(data, statusCode);

        /// <summary>Формирует HTML-страницу из шаблона.</summary>
        protected IHttpResult Page(string templatePath, object model, int statusCode = 200)
            => new PageResult(templatePath, model, statusCode);
    }
}
