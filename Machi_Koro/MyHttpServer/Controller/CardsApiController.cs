using System;
using System.Linq;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/cards")]
    public class CardsApiController : BaseController
    {
        private readonly CardRepository _cardRepo;

        public CardsApiController()
        {
            _cardRepo = new CardRepository(DbContextProvider.Db!);
        }

        [Get("list")]
        public async Task<IHttpResult> GetCards(string? type = null)
        {
            var cards = await _cardRepo.GetAllAsync();

            if (!string.IsNullOrEmpty(type) && type != "all")
            {
                cards = cards.Where(c => c.type == type).ToList();
            }

            return Json(cards);
        }
    }
}