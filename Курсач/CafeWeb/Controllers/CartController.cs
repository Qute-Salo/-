using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;

namespace CafeWeb.Controllers
{
    public class CartController : Controller
    {
        private readonly RestaurantDbContext _context;

        public CartController(RestaurantDbContext context)
        {
            _context = context;
        }

        private int GetUserId()
        {
            var userIdStr = HttpContext.Request.Cookies["UserId"];
            return int.TryParse(userIdStr, out int id) ? id : 0;
        }

        // Отображение корзины
        public async Task<IActionResult> Index()
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            // Ищем активную корзину пользователя
            var cartOrder = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == "Корзина");

            // Передаем только те столики, которые забронированы текущим пользователем
            ViewBag.Tables = await _context.Tables
                .Where(t => t.BookedByUserId == userId)
                .ToListAsync();

            return View(cartOrder);
        }

        // Добавление товара в корзину
        [HttpPost]
        public async Task<IActionResult> AddToCart(int menuItemId)
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var menuItem = await _context.MenuItems.FindAsync(menuItemId);
            if (menuItem == null) return NotFound();

            // Ищем корзину, если нет - создаем
            var cartOrder = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == "Корзина");

            if (cartOrder == null)
            {
                cartOrder = new Order
                {
                    UserId = userId,
                    Status = "Корзина",
                    PaymentStatus = "Не оплачен",
                    TableNumber = 0, // Установим при оформлении
                    TotalCost = 0
                };
                _context.Orders.Add(cartOrder);
                await _context.SaveChangesAsync();
            }

            // Проверяем, есть ли уже это блюдо в корзине
            var existingItem = cartOrder.OrderItems.FirstOrDefault(oi => oi.MenuItemId == menuItemId);
            if (existingItem != null)
            {
                existingItem.Quantity++;
            }
            else
            {
                cartOrder.OrderItems.Add(new OrderItem
                {
                    OrderId = cartOrder.Id,
                    MenuItemId = menuItemId,
                    Quantity = 1,
                    Price = menuItem.Price
                });
            }

            cartOrder.TotalCost = cartOrder.OrderItems.Sum(i => i.Price * i.Quantity);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Блюдо «{menuItem.Name}» добавлено в корзину!";
            return RedirectToAction("Index", "Menu");
        }

        // Удаление товара из корзины (поштучно)
        [HttpPost]
        public async Task<IActionResult> RemoveFromCart(int orderItemId)
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var orderItem = await _context.Set<OrderItem>()
                .Include(oi => oi.Order)
                .FirstOrDefaultAsync(oi => oi.Id == orderItemId && oi.Order.UserId == userId && oi.Order.Status == "Корзина");

            if (orderItem != null)
            {
                if (orderItem.Quantity > 1)
                {
                    orderItem.Quantity--;
                }
                else
                {
                    _context.Set<OrderItem>().Remove(orderItem);
                }

                await _context.SaveChangesAsync();

                // Пересчитываем итоговую стоимость
                var order = await _context.Orders.Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == orderItem.OrderId);
                if (order != null)
                {
                    order.TotalCost = order.OrderItems.Sum(i => i.Price * i.Quantity);
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // Оформление заказа
        [HttpPost]
        public async Task<IActionResult> Checkout(int tableNumber, string paymentMethod)
        {
            int userId = GetUserId();
            if (userId == 0) return RedirectToAction("Login", "Auth");

            var cartOrder = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == "Корзина");

            if (cartOrder == null || !cartOrder.OrderItems.Any())
            {
                TempData["Error"] = "Корзина пуста.";
                return RedirectToAction(nameof(Index));
            }

            // Проверяем, действительно ли стол забронирован этим пользователем
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == tableNumber);
            if (table == null || table.BookedByUserId != userId)
            {
                TempData["Error"] = "Вы не можете оформить заказ на этот столик. Пожалуйста, забронируйте его сначала.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FindAsync(userId);

            // Обработка оплаты
            if (paymentMethod == "Balance")
            {
                if ((user.Balance ?? 0) >= cartOrder.TotalCost)
                {
                    user.Balance -= cartOrder.TotalCost;
                    cartOrder.PaymentStatus = "Оплачен";
                }
                else
                {
                    TempData["Error"] = "Недостаточно средств на балансе.";
                    return RedirectToAction(nameof(Index));
                }
            }
            else
            {
                cartOrder.PaymentStatus = "На месте (Ожидает)";
            }

            // Переводим заказ в работу
            cartOrder.Status = "Ожидает";
            cartOrder.TableNumber = tableNumber;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Заказ успешно оформлен и передан на кухню!";
            return RedirectToAction("Index", "Profile");
        }
    }
}