using System.Collections.Generic;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("cards")]
    public class CardsController : BaseController
    {
        private readonly CardRepository _cardRepo;

        public CardsController()
        {
            _cardRepo = new CardRepository(DbContextProvider.Db!);
        }

        [Get("")]
        public async Task<IHttpResult> Index()
        {
            var cards = await _cardRepo.GetAllAsync();

            return Page("Cards/Index.html", new
            {
                Count = cards.Count,
                Cards = cards
            });
        }
    }
}
