using System;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/faq")]
    public class FaqController : BaseController
    {
        private readonly QuestionRepository _questionRepo;

        public FaqController()
        {
            _questionRepo = new QuestionRepository(DbContextProvider.Db!);
        }

        [Post("send")]
        public async Task<IHttpResult> Send(string name, string email, string message)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
                    return Json(new { success = false, message = "Заполните все поля" }, 400);

                var question = new Question
                {
                    username = name,
                    email = email,
                    message = message,
                    createdat = DateTime.Now
                };

                await _questionRepo.AddAsync(question);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, 500);
            }
        }
    }
}
