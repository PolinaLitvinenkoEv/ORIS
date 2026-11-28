using MyHttpServer.Models;
using MiniHttpServer.ORM;

namespace MyHttpServer.Repositories
{
    public class QuestionRepository : BaseRepository<Question>
    {
        protected override string TableName => "questions";
        public QuestionRepository(IOrmContext db) : base(db) { }
    }
}
