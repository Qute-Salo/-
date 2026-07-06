using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;

namespace CafeWeb.Controllers
{
    public class OrderController : Controller
    {
        private readonly RestaurantDbContext _context;

        public OrderController(RestaurantDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var role = HttpContext.Request.Cookies["UserRole"];
            var adminMode = HttpContext.Request.Cookies["AdminMode"];

            if (string.IsNullOrEmpty(role) || (role == "Клиент" && adminMode != "true"))
                return RedirectToAction("Index", "Menu");

            // ИСПРАВЛЕНО: Добавлен явный Include для корректной подгрузки OrderItems и MenuItem
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Include(o => o.User)
                .Where(o => o.Status != "Корзина")
                .OrderByDescending(o => o.Id)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int id, string newStatus, string statusType)
        {
            var userRole = HttpContext.Request.Cookies["UserRole"];
            var adminMode = HttpContext.Request.Cookies["AdminMode"];
            bool isAdmin = (userRole == "Администратор" || adminMode == "true");

            // ИСПРАВЛЕНО: Загружаем заказ сразу с позициями меню для списания
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order != null)
            {
                if (statusType == "Cooking")
                {
                    // Строгая проверка для Повара
                    if (!isAdmin && userRole == "Повар")
                    {
                        if (newStatus != "Готовится" && newStatus != "Готово")
                            return RedirectToAction(nameof(Index));
                    }

                    // Строгая проверка для Официанта
                    if (!isAdmin && userRole == "Официант")
                    {
                        if (newStatus != "Выдан" && newStatus != "Завершен")
                            return RedirectToAction(nameof(Index));
                    }

                    string oldStatus = order.Status;

                    // ---- БЛОК СПИСАНИЯ ПРОДУКТОВ СО СКЛАДА ----
                    // Если новый статус финальный ("Выдан" или "Завершен"), а старый статус еще НЕ был финальным
                    if ((newStatus == "Выдан" || newStatus == "Завершен") && oldStatus != "Выдан" && oldStatus != "Завершен")
                    {
                        foreach (var orderItem in order.OrderItems)
                        {
                            if (orderItem.MenuItem == null) continue;

                            // Получаем рецепт этого блюда
                            var ingredients = await _context.RecipeIngredients
                                .Where(ri => ri.MenuItemId == orderItem.MenuItemId)
                                .ToListAsync();

                            foreach (var ingredient in ingredients)
                            {
                                // Находим продукт на складе
                                var warehouseItem = await _context.Warehouses.FindAsync(ingredient.WarehouseId);
                                if (warehouseItem != null)
                                {
                                    // Количество в рецепте (RequiredQuantity) * количество порций в заказе
                                    decimal amountToDeduct = ingredient.RequiredQuantity * orderItem.Quantity;

                                    // Уменьшаем количество на складе
                                    warehouseItem.Quantity -= amountToDeduct;

                                    // Защита от ухода в отрицательные значения
                                    if (warehouseItem.Quantity < 0)
                                    {
                                        warehouseItem.Quantity = 0;
                                    }
                                }
                            }
                        }
                    }
                    // -------------------------------------------

                    order.Status = newStatus;

                    // Освобождаем столик и отвязываем клиента при завершении заказа
                    if (newStatus == "Завершен")
                    {
                        var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == order.TableNumber);
                        if (table != null)
                        {
                            table.Status = "Свободен";
                            table.BookedByUserId = null;
                        }
                    }
                }
                else if (statusType == "Payment")
                {
                    // Повар вообще не имеет права трогать оплату
                    if (!isAdmin && userRole == "Повар") return RedirectToAction(nameof(Index));

                    // Официант может только подтвердить оплату (но не отменить её)
                    if (!isAdmin && userRole == "Официант")
                    {
                        if (newStatus != "Оплачен") return RedirectToAction(nameof(Index));
                    }

                    order.PaymentStatus = newStatus;
                }

                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var userRole = HttpContext.Request.Cookies["UserRole"];
            var adminMode = HttpContext.Request.Cookies["AdminMode"];
            if (userRole != "Администратор" && adminMode != "true") return RedirectToAction("Index", "Menu");

            var order = await _context.Orders.FindAsync(id);
            if (order != null)
            {
                var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableNumber == order.TableNumber);
                if (table != null)
                {
                    table.Status = "Свободен";
                    table.BookedByUserId = null;
                }

                _context.Orders.Remove(order);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}