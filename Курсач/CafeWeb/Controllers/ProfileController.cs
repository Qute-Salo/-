using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;
using System.Globalization;

namespace CafeWeb.Controllers
{
    public class ProfileController : Controller
    {
        private readonly RestaurantDbContext _context;

        public ProfileController(RestaurantDbContext context)
        {
            _context = context;
        }

        // GET: Личный кабинет (История заказов и баланс)
        public async Task<IActionResult> Index()
        {
            var userIdStr = HttpContext.Request.Cookies["UserId"];
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            // Загружаем пользователя вместе со всеми его заказами и составом этих заказов
            var user = await _context.Users
                .Include(u => u.Orders)
                    .ThenInclude(o => o.OrderItems)
                        .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return NotFound();

            return View(user);
        }

        // GET: Страница фейкового пополнения баланса (Окно оплаты)
        [HttpGet]
        public IActionResult TopUpBalance()
        {
            // Проверяем, авторизован ли пользователь
            if (!Request.Cookies.ContainsKey("UserId"))
                return RedirectToAction("Login", "Auth");

            return View();
        }

        // POST: Обработка фейкового платежа из банковской формы
        [HttpPost]
        public async Task<IActionResult> TopUpBalance(string amount)
        {
            if (!Request.Cookies.ContainsKey("UserId"))
                return RedirectToAction("Login", "Auth");

            decimal parsedAmount = 0;

            // Надежно парсим полученную из формы строку с поддержкой точек и запятых
            if (!string.IsNullOrEmpty(amount))
            {
                amount = amount.Replace(",", ".");
                decimal.TryParse(amount, NumberStyles.Any, CultureInfo.InvariantCulture, out parsedAmount);
            }

            if (parsedAmount <= 0)
            {
                ViewBag.Error = "Сумма пополнения должна быть больше нуля.";
                return View();
            }

            // Получаем ID пользователя из куки и зачисляем деньги
            var userIdStr = HttpContext.Request.Cookies["UserId"];
            if (int.TryParse(userIdStr, out int userId))
            {
                var user = await _context.Users.FindAsync(userId);
                if (user != null)
                {
                    // Начисляем деньги на баланс (учитываем возможный null у свойства Balance)
                    user.Balance = (user.Balance ?? 0) + parsedAmount;
                    await _context.SaveChangesAsync();

                    // Сохраняем сообщение для вывода в профиле
                    TempData["SuccessMessage"] = $"Баланс успешно пополнен на {parsedAmount.ToString("0.00", CultureInfo.InvariantCulture)} BYN!";
                    return RedirectToAction(nameof(Index));
                }
            }

            return RedirectToAction("Login", "Auth");
        }

        // POST: Ручная оплата заказа с баланса
        [HttpPost]
        public async Task<IActionResult> PayOrder(int orderId)
        {
            var userIdStr = HttpContext.Request.Cookies["UserId"];
            if (int.TryParse(userIdStr, out int userId))
            {
                var user = await _context.Users.FindAsync(userId);
                var order = await _context.Orders.FindAsync(orderId);

                if (user != null && order != null && order.UserId == userId && order.PaymentStatus != "Оплачен")
                {
                    if ((user.Balance ?? 0) >= order.TotalCost)
                    {
                        user.Balance -= order.TotalCost;
                        order.PaymentStatus = "Оплачен";

                        // Если заказ уже был выдан, и его только что оплатили — освобождаем столик
                        if (order.Status == "Выдан")
                        {
                            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == order.TableNumber);
                            if (table != null) table.Status = "Свободен";
                        }

                        await _context.SaveChangesAsync();
                        TempData["Success"] = "Заказ успешно оплачен!";
                    }
                    else
                    {
                        TempData["Error"] = "Недостаточно средств на балансе для оплаты этого заказа.";
                    }
                }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}