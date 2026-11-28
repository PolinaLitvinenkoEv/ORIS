using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.ORM;
using System;

namespace Tests
{
    [TestClass]
    public class OrmTests
    {
        [TestMethod]
        public void OrmContext_Constructor_ShouldThrowException_IfConnectionStringIsEmpty()
        {
            Assert.ThrowsException<ArgumentException>(() => new OrmContext(""));
            Assert.ThrowsException<ArgumentException>(() => new OrmContext("   "));
        }

        [TestMethod]
        public async Task OrmContext_GetAllAsync_ShouldThrowException_OnMaliciousTableName()
        {
            var context = new OrmContext("Host=localhost;Database=test;Username=postgres;Password=123");

            string maliciousTableName = "users; DROP TABLE users;--";

            await Assert.ThrowsExceptionAsync<ArgumentException>(async () =>
            {
                await context.GetAllAsync<object>(maliciousTableName);
            });
        }

        [TestMethod]
        public async Task OrmContext_DeleteAsync_ShouldThrowException_OnInvalidTableName()
        {
            var context = new OrmContext("Host=localhost;Database=test;Username=postgres;Password=123");

            await Assert.ThrowsExceptionAsync<ArgumentException>(async () =>
            {
                await context.DeleteAsync("users WHERE 1=1 --", 1);
            });
        }
    }
}
