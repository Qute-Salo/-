using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeWeb.Models;

namespace CafeWeb.Controllers
{
    public class AdminController : Controller
    {
        private readonly RestaurantDbContext _context;

        public AdminController(RestaurantDbContext context)
        {
            _context = context;
        }

        private bool CheckAccess()
        {
            var role = HttpContext.Request.Cookies["UserRole"];
            return role == "Администратор" || role == "Менеджер";
        }

        // ГЛАВНЫЙ ХАБ
        public IActionResult Index()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            return View();
        }

        // ---------------- СКЛАД ----------------

        public async Task<IActionResult> Warehouse()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var warehouseItems = await _context.Warehouses.ToListAsync();
            return View(warehouseItems);
        }

        public IActionResult Create()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Warehouse warehouseItem)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            _context.Warehouses.Add(warehouseItem);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Warehouse));
        }

        // ИСПРАВЛЕНО: Переименовано в EditWarehouse, чтобы не конфликтовать с Edit блюд
        public async Task<IActionResult> EditWarehouse(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var item = await _context.Warehouses.FindAsync(id);
            if (item == null) return NotFound();

            return View(item); // Теперь будет искать Views/Admin/EditWarehouse.cshtml
        }

        // ИСПРАВЛЕНО: Переименовано в EditWarehouse
        [HttpPost]
        public async Task<IActionResult> EditWarehouse(Warehouse warehouseItem)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            if (ModelState.IsValid)
            {
                _context.Warehouses.Update(warehouseItem);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Warehouse));
            }
            return View(warehouseItem);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var item = await _context.Warehouses.FindAsync(id);
            if (item != null)
            {
                _context.Warehouses.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Warehouse));
        }

        // ---------------- ЗАЯВКИ ----------------

        public async Task<IActionResult> PendingUsers()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var users = await _context.Users.Where(u => !u.IsApproved).ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveUser(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                user.IsApproved = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(PendingUsers));
        }

        // ---------------- МЕНЮ (CRUD) ----------------

        public async Task<IActionResult> Menu()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var menuItems = await _context.MenuItems.ToListAsync();
            return View(menuItems);
        }

        public IActionResult CreateMenuItem()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateMenuItem(MenuItem menuItem)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            _context.MenuItems.Add(menuItem);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Menu));
        }

        [HttpGet]
        public async Task<IActionResult> EditMenuItem(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var menuItem = await _context.MenuItems.FindAsync(id);
            if (menuItem == null)
            {
                return NotFound();
            }
            return View(menuItem);
        }

        [HttpPost]
        public async Task<IActionResult> EditMenuItem(MenuItem menuItem)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            // Вытаскиваем сырую строку цены из запроса формы
            var rawPrice = Request.Form["Price"].ToString();
            if (!string.IsNullOrEmpty(rawPrice))
            {
                // Принудительно заменяем запятую на точку на случай, если браузер где-то подставил запятую
                rawPrice = rawPrice.Replace(",", ".");

                // Парсим с использованием InvariantCulture (чтобы точка всегда читалась как разделитель дробной части)
                if (decimal.TryParse(rawPrice, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal parsedPrice))
                {
                    menuItem.Price = parsedPrice;

                    // Удаляем ошибку валидации для поля Price, так как мы его распарсили вручную
                    ModelState.Remove("Price");
                }
            }

            if (ModelState.IsValid)
            {
                _context.MenuItems.Update(menuItem);
                await _context.SaveChangesAsync();

                return RedirectToAction("Menu");
            }

            return View(menuItem);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var item = await _context.MenuItems.FindAsync(id);
            if (item != null)
            {
                _context.MenuItems.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Menu));
        }

        // ---------------- ПОЛЬЗОВАТЕЛИ (ЧЕРНЫЙ СПИСОК) ----------------

        public async Task<IActionResult> Users()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var usersList = await _context.Users.ToListAsync();
            return View(usersList);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleBlock(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                user.IsBlocked = !user.IsBlocked;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Users));
        }

        // ---------------- РЕЦЕПТУРА (СОСТАВ БЛЮДА) ----------------

        public async Task<IActionResult> Recipe(int menuItemId)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var menuItem = await _context.MenuItems
                .Include(m => m.RecipeIngredients)
                .ThenInclude(ri => ri.Warehouse)
                .FirstOrDefaultAsync(m => m.Id == menuItemId);

            if (menuItem == null) return NotFound();

            ViewBag.WarehouseItems = await _context.Warehouses.ToListAsync();

            return View(menuItem);
        }

        [HttpPost]
        public async Task<IActionResult> AddIngredient(int MenuItemId, int WarehouseId, string RequiredQuantity)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            decimal qty = 0;
            if (!string.IsNullOrEmpty(RequiredQuantity))
            {
                RequiredQuantity = RequiredQuantity.Replace(",", ".");
                decimal.TryParse(RequiredQuantity, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out qty);
            }

            var ingredient = new RecipeIngredient
            {
                MenuItemId = MenuItemId,
                WarehouseId = WarehouseId,
                RequiredQuantity = qty
            };

            _context.RecipeIngredients.Add(ingredient);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Recipe), new { menuItemId = MenuItemId });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveIngredient(int id, int menuItemId)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var ingredient = await _context.RecipeIngredients.FindAsync(id);
            if (ingredient != null)
            {
                _context.RecipeIngredients.Remove(ingredient);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Recipe), new { menuItemId = menuItemId });
        }

        // --- УПРАВЛЕНИЕ СТОЛИКАМИ ---
        public async Task<IActionResult> Tables()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            var tables = await _context.Tables.OrderBy(t => t.TableNumber).ToListAsync();
            return View(tables);
        }

        [HttpPost]
        public async Task<IActionResult> AddTable(int tableNumber, int seats)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            if (!await _context.Tables.AnyAsync(t => t.TableNumber == tableNumber))
            {
                _context.Tables.Add(new Table { TableNumber = tableNumber, Seats = seats, Status = "Свободен" });
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Tables));
        }

        [HttpPost]
        public async Task<IActionResult> EditTable(int id, int seats, string status)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            var table = await _context.Tables.FindAsync(id);
            if (table != null)
            {
                table.Seats = seats;
                table.Status = status;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Tables));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTable(int id)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");
            var table = await _context.Tables.FindAsync(id);
            if (table != null)
            {
                _context.Tables.Remove(table);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Tables));
        }

        // --- СТАТИСТИКА И ОТЧЕТЫ ---
        public async Task<IActionResult> Statistics()
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var completedOrders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.Status == "Завершен" && o.PaymentStatus == "Оплачен")
                .ToListAsync();

            decimal totalRevenue = completedOrders.Sum(o => o.TotalCost);
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalOrdersCount = completedOrders.Count;

            var popularItems = completedOrders
                .SelectMany(o => o.OrderItems)
                .GroupBy(oi => oi.MenuItem.Name)
                .Select(g => new
                {
                    Name = g.Key,
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    TotalEarned = g.Sum(oi => oi.Quantity * oi.Price)
                })
                .OrderByDescending(x => x.QuantitySold)
                .Take(5)
                .ToList();

            ViewBag.PopularItems = popularItems;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateMenuImage(int id, string imageUrl)
        {
            if (!CheckAccess()) return RedirectToAction("Index", "Menu");

            var menuItem = await _context.MenuItems.FindAsync(id);
            if (menuItem != null)
            {
                menuItem.ImageUrl = imageUrl;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Recipe), new { menuItemId = id });
        }
    }
}