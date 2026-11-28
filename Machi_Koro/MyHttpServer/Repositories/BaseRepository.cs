using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MiniHttpServer.ORM;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories
{
    public abstract class BaseRepository<T> where T : class, new()
    {
        protected readonly IOrmContext Db;
        protected abstract string TableName { get; }

        protected BaseRepository(IOrmContext db)
        {
            Db = db;
        }

        public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await Db.GetAllAsync<T>(TableName, cancellationToken);
        }

        public virtual async Task<int> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            return await Db.InsertAsync(TableName, entity, cancellationToken);
        }

        public virtual async Task<int> UpdateAsync(int id, T entity, CancellationToken cancellationToken = default)
        {
            return await Db.UpdateAsync(TableName, id, entity, cancellationToken);
        }

        public virtual async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Db.DeleteAsync(TableName, id, cancellationToken);
        }
    }

}
