using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MiniHttpServer.ORM;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories
{
    public class FeedbackRepository : BaseRepository<Feedback>
    {
        protected override string TableName => "feedbacks";

        public FeedbackRepository(IOrmContext db) : base(db) { }
    }

}
