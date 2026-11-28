using System;
using System.Threading.Tasks;
using System.Linq;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/admin")]
    public class AdminController : BaseController
    {
        private readonly UserRepository _userRepo;
        private readonly FeedbackRepository _feedbackRepo;
        private readonly CardRepository _cardRepo;
        private readonly CoinRepository _coinRepo;
        private readonly QuestionRepository _questionRepo;

        public AdminController()
        {
            _userRepo = new UserRepository(DbContextProvider.Db!);
            _feedbackRepo = new FeedbackRepository(DbContextProvider.Db!);
            _cardRepo = new CardRepository(DbContextProvider.Db!);
            _coinRepo = new CoinRepository(DbContextProvider.Db!);
            _questionRepo = new QuestionRepository(DbContextProvider.Db!);
        }

        [Post("login")]
        public async Task<IHttpResult> Login(string loginOrEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(loginOrEmail) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Заполните все поля" }, 400);

            User? user = null;

            if (loginOrEmail.Contains("@"))
            {
                user = await _userRepo.GetByEmailAsync(loginOrEmail);
            }
            else
            {
                user = await _userRepo.GetByUsernameAsync(loginOrEmail);
            }

            if (user == null || user.passwordhash != password || user.role != "Admin")
            {
                return Json(new { success = false, message = "Неверные данные или нет прав" }, 401);
            }

            string token = Guid.NewGuid().ToString();

            Context.Response.SetCookie(new System.Net.Cookie("admin_session", token)
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(1)
            });

            return Json(new { success = true, token = token });
        }

        [Get("logout")]
        public IHttpResult Logout()
        {
            Context.Response.SetCookie(new System.Net.Cookie("admin_session", "deleted")
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(-1)
            });
            return Html("<script>window.location.href='/admin_login.html';</script>");
        }

        [Get("feedbacks")]
        public async Task<IHttpResult> GetFeedbacks()
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var feedbacks = await _feedbackRepo.GetAllAsync();
            return Json(feedbacks);
        }

        [Post("feedback/delete")]
        public async Task<IHttpResult> DeleteFeedback(int id)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            await _feedbackRepo.DeleteAsync(id);
            return Json(new { success = true });
        }

        [Get("cards")]
        public async Task<IHttpResult> GetCards()
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var cards = await _cardRepo.GetAllAsync();
            var sortedCards = cards.OrderBy(c => c.id).ToList();
            return Json(sortedCards);
        }

        [Post("card/add")]
        public async Task<IHttpResult> AddCard(string title, string type, string typename, string imagepath, string backimage, int cost, string effect)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);

            var card = new Card
            {
                title = title,
                type = type,
                typename = typename,
                imagepath = imagepath,
                backimage = backimage,
                cost = cost,
                effect = effect
            };

            await _cardRepo.AddAsync(card);
            return Json(new { success = true });
        }

        [Post("card/update")]
        public async Task<IHttpResult> UpdateCard(int id, string title, string type, string typename, string imagepath, string backimage, int cost, string effect)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);

            var card = new Card
            {
                id = id,
                title = title,
                type = type,
                typename = typename,
                imagepath = imagepath,
                backimage = backimage,
                cost = cost,
                effect = effect
            };

            await _cardRepo.UpdateAsync(id, card);
            return Json(new { success = true });
        }

        [Post("card/delete")]
        public async Task<IHttpResult> DeleteCard(int id)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            await _cardRepo.DeleteAsync(id);
            return Json(new { success = true });
        }

        [Get("coins")]
        public async Task<IHttpResult> GetCoins()
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var coins = await _coinRepo.GetAllAsync();
            return Json(coins);
        }

        [Post("coin/add")]
        public async Task<IHttpResult> AddCoin(int value, string title, string frontimage, string backimage)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var coin = new Coin { value = value, title = title, frontimage = frontimage, backimage = backimage };
            await _coinRepo.AddAsync(coin);
            return Json(new { success = true });
        }

        [Post("coin/update")]
        public async Task<IHttpResult> UpdateCoin(int id, int value, string title, string frontimage, string backimage)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var coin = new Coin { id = id, value = value, title = title, frontimage = frontimage, backimage = backimage };
            await _coinRepo.UpdateAsync(id, coin);
            return Json(new { success = true });
        }

        [Post("coin/delete")]
        public async Task<IHttpResult> DeleteCoin(int id)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            await _coinRepo.DeleteAsync(id);
            return Json(new { success = true });
        }

        [Get("questions")]
        public async Task<IHttpResult> GetQuestions()
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            var questions = await _questionRepo.GetAllAsync();
            return Json(questions);
        }

        [Post("question/delete")]
        public async Task<IHttpResult> DeleteQuestion(int id)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);
            await _questionRepo.DeleteAsync(id);
            return Json(new { success = true });
        }

        [Post("question/answer")]
        public async Task<IHttpResult> AnswerQuestion(int id, string answer)
        {
            if (!IsAuthorized()) return Json(new { error = "Доступ запрещен" }, 403);

            var questions = await _questionRepo.GetAllAsync();
            var question = questions.FirstOrDefault(q => q.id == id);

            if (question == null) return Json(new { success = false, message = "Вопрос не найден" }, 404);

            question.answer = answer;
            await _questionRepo.UpdateAsync(id, question);

            return Json(new { success = true });
        }

        private bool IsAuthorized()
        {
            var cookie = Context.Request.Cookies["admin_session"];
            return cookie != null && !string.IsNullOrEmpty(cookie.Value) && cookie.Value != "deleted";
        }
    }
}