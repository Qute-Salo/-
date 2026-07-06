using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;

namespace CafeWeb.Controllers
{
    public class BookingController : Controller
    {
        private readonly RestaurantDbContext _context;

        public BookingController(RestaurantDbContext context)
        {
            _context = context;
        }

        private int GetUserId()
        {
            var userIdStr = HttpContext.Request.Cookies["UserId"];
            return int.TryParse(userIdStr, out int id) ? id : 0;
        }

        public async Task<IActionResult> Index()
        {
            var tables = await _context.Tables.OrderBy(t => t.TableNumber).ToListAsync();
            ViewBag.CurrentUserId = GetUserId();
            return View(tables);
        }

        [HttpPost]
        public async Task<IActionResult> Book(int tableId)
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var table = await _context.Tables.FindAsync(tableId);
            if (table != null && table.Status == "Свободен")
            {
                table.Status = "Забронирован"; // Новый промежуточный статус
                table.BookedByUserId = userId;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> CancelBooking(int tableId)
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var table = await _context.Tables.FindAsync(tableId);

            // Проверяем, есть ли активные заказы на этот стол (если статус заказа не "Завершен" и не "Корзина")
            bool hasOrders = await _context.Orders.AnyAsync(o =>
                o.TableNumber == table.TableNumber &&
                o.Status != "Корзина" &&
                o.Status != "Завершен");

            if (table != null && table.BookedByUserId == userId)
            {
                if (hasOrders)
                {
                    TempData["Error"] = "Нельзя отменить бронь: на этот столик уже готовится заказ.";
                }
                else
                {
                    table.Status = "Свободен";
                    table.BookedByUserId = null;
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}