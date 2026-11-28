using System;
using System.Threading.Tasks;
using MyHttpServer.Attributes;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controller
{
    [HttpController("api/auth")]
    public class AuthController : BaseController
    {
        private readonly UserRepository _userRepo;

        public AuthController()
        {
            _userRepo = new UserRepository(DbContextProvider.Db!);
        }

        [Post("register")]
        public async Task<IHttpResult> Register(string username, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Заполните все поля" }, 400);

            var emailRegex = new System.Text.RegularExpressions.Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            if (!emailRegex.IsMatch(email))
                return Json(new { success = false, message = "Некорректный формат Email" }, 400);

            var existingUsername = await _userRepo.GetByUsernameAsync(username);
            if (existingUsername != null)
                return Json(new { success = false, message = "Пользователь с таким логином уже существует" }, 400);

            var existingEmail = await _userRepo.GetByEmailAsync(email);
            if (existingEmail != null)
                return Json(new { success = false, message = "Пользователь с таким email уже зарегистрирован" }, 400);

            var user = new User
            {
                username = username,
                email = email,
                passwordhash = password, 
                role = "User"
            };

            await _userRepo.AddAsync(user);

            return Json(new { success = true, message = "Регистрация успешна" });
        }

        [Post("login")]
        public async Task<IHttpResult> Login(string loginOrEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(loginOrEmail) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Заполните все поля" }, 400);

            User? user = null;

            if (loginOrEmail.Contains("@"))
            {
                user = await _userRepo.GetByEmailAsync(loginOrEmail);
            }
            else
            {
                user = await _userRepo.GetByUsernameAsync(loginOrEmail);
            }

            if (user == null || user.passwordhash != password)
                return Json(new { success = false, message = "Неверный логин/email или пароль" }, 401);

            string token = Guid.NewGuid().ToString();

            Context.Response.SetCookie(new System.Net.Cookie("user_session", token)
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(1)
            });

            return Json(new { success = true, token = token, role = user.role });
        }

        [Get("logout")]
        public IHttpResult Logout()
        {
            Context.Response.SetCookie(new System.Net.Cookie("user_session", "deleted")
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(-1)
            });
            return Json(new { success = true });
        }

        [Get("check")]
        public IHttpResult CheckAuth()
        {
            var cookie = Context.Request.Cookies["user_session"];
            if (cookie != null && !string.IsNullOrEmpty(cookie.Value))
                return Json(new { authorized = true });

            return Json(new { authorized = false });
        }
    }
}