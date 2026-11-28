using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MiniHttpServer.ORM;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories
{
    public class CoinRepository : BaseRepository<Coin>
    {
        protected override string TableName => "coins";

        public CoinRepository(IOrmContext db) : base(db) { }
    }

}
