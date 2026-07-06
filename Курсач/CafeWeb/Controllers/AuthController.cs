using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;

namespace CafeWeb.Controllers
{
    public class AuthController : Controller
    {
        private readonly RestaurantDbContext _context;

        public AuthController(RestaurantDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Login(int? userId)
        {
            if (userId.HasValue)
            {
                var testUser = await _context.Users.FindAsync(userId.Value);
                if (testUser != null)
                {
                    Response.Cookies.Append("UserId", testUser.Id.ToString());
                    Response.Cookies.Append("UserRole", testUser.Role);
                    Response.Cookies.Append("UserName", testUser.FullName);

                    // Если это реальный админ или мы уже в режиме админ-теста, сохраняем режим
                    if (userId.Value == 4 || HttpContext.Request.Cookies["AdminMode"] == "true")
                    {
                        Response.Cookies.Append("AdminMode", "true");
                    }

                    return RedirectToAction("Index", "Menu");
                }
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string contactInfo, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.ContactInfo == contactInfo && u.Password == password);

            if (user != null)
            {
                if (!user.IsApproved)
                {
                    ViewBag.Error = "Ваш аккаунт ожидает подтверждения администратором.";
                    return View();
                }

                Response.Cookies.Append("UserId", user.Id.ToString());
                Response.Cookies.Append("UserRole", user.Role);
                Response.Cookies.Append("UserName", user.FullName);

                // Если входит настоящий администратор, включаем режим Бога
                if (user.Role == "Администратор")
                {
                    Response.Cookies.Append("AdminMode", "true");
                }
                else
                {
                    Response.Cookies.Delete("AdminMode");
                }

                return RedirectToAction("Index", "Menu");
            }

            ViewBag.Error = "Неверный телефон/логин или пароль.";
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(User newUser)
        {
            if (await _context.Users.AnyAsync(u => u.ContactInfo == newUser.ContactInfo))
            {
                ViewBag.Error = "Пользователь с такими контактными данными уже существует.";
                return View(newUser);
            }

            if (newUser.Role == "Клиент")
            {
                newUser.IsApproved = true;
            }
            else
            {
                newUser.IsApproved = false;
            }

            newUser.Balance = 0;

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Регистрация успешна! " +
                (!newUser.IsApproved ? "Ожидайте подтверждения администратором." : "Можете войти.");

            return RedirectToAction("Login");
        }

        public IActionResult Logout()
        {
            Response.Cookies.Delete("UserId");
            Response.Cookies.Delete("UserRole");
            Response.Cookies.Delete("UserName");
            Response.Cookies.Delete("AdminMode");
            return RedirectToAction("Index", "Menu");
        }
    }
}