using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MiniHttpServer.ORM;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories
{
    public class CardRepository : BaseRepository<Card>
    {
        protected override string TableName => "cards";

        public CardRepository(IOrmContext db) : base(db) { }
    }

}
