using System;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/coins")]
    public class CoinsApiController : BaseController
    {
        private readonly CoinRepository _coinRepo;

        public CoinsApiController()
        {
            _coinRepo = new CoinRepository(DbContextProvider.Db!);
        }

        [Get("list")]
        public async Task<IHttpResult> GetCoins()
        {
            var coins = await _coinRepo.GetAllAsync();
            return Json(coins);
        }
    }
}