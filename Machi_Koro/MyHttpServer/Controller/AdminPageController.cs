using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("admin")]
    public class AdminPageController : BaseController
    {
        private readonly CardRepository _cardRepo;
        private readonly FeedbackRepository _feedbackRepo;
        private readonly QuestionRepository _questionRepo;
        private readonly UserRepository _userRepo;

        public AdminPageController()
        {
            _cardRepo = new CardRepository(DbContextProvider.Db!);
            _feedbackRepo = new FeedbackRepository(DbContextProvider.Db!);
            _questionRepo = new QuestionRepository(DbContextProvider.Db!);
            _userRepo = new UserRepository(DbContextProvider.Db!);
        }

        [Get("stats")]
        public async Task<IHttpResult> Stats()
        {
            var cookie = Context.Request.Cookies["admin_session"];
            if (cookie == null || string.IsNullOrEmpty(cookie.Value) || cookie.Value == "deleted")
            {
                return Html("<script>window.location.href='/admin_login.html';</script>");
            }

            var cards = await _cardRepo.GetAllAsync();
            var feedbacks = await _feedbackRepo.GetAllAsync();
            var questions = await _questionRepo.GetAllAsync();
            var users = await _userRepo.GetAllAsync();

            return Page("Admin/Stats.html", new
            {
                CardsCount = cards.Count,
                FeedbacksCount = feedbacks.Count,
                QuestionsCount = questions.Count,
                UsersCount = users.Count
            });
        }
    }
}