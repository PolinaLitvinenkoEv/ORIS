using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/feedback")]
    public class FeedbackController : BaseController
    {
        private readonly FeedbackRepository _feedbackRepo;

        public FeedbackController()
        {
            _feedbackRepo = new FeedbackRepository(DbContextProvider.Db!);
        }

        [Post("send")]
        public async Task<IHttpResult> Send(string name, string email, string subject, string message)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message))
                {
                    return Json(new { success = false, message = "Все поля обязательны для заполнения." }, 400);
                }
                var emailRegex = new System.Text.RegularExpressions.Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                if (!emailRegex.IsMatch(email))
                {
                    return Json(new { success = false, message = "Некорректный формат Email." }, 400);
                }

                var feedback = new Feedback
                {
                    username = name,
                    email = email,
                    subject = subject,
                    message = message,
                    createdat = DateTime.Now
                };

                await _feedbackRepo.AddAsync(feedback);

                return Json(new { success = true, message = "Спасибо! Ваше сообщение отправлено." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при сохранении отзыва: {ex.Message}");
                return Json(new { success = false, message = "Внутренняя ошибка сервера. Попробуйте позже." }, 500);
            }
        }
    }
}
