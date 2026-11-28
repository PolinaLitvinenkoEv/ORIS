using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MiniHttpServer.ORM;

namespace MyHttpServer.Framework
{
    public static class DbContextProvider
    {
        public static IOrmContext? Db { get; private set; }

        public static void Initialize(string connectionString)
        {
            Db = new OrmContext(connectionString);
        }
    }

}
