using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SweetTreatsBakery.Data;
using SweetTreatsBakery.Models;
using SweetTreatsBakery.Helpers;

namespace SweetTreatsBakery.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminController : Controller
    {
        private readonly BakeryDbContext _context;

        public AdminController(BakeryDbContext context)
        {
            _context = context;
        }

        // GET: /Admin (Dashboard Dashboard)
        public async Task<IActionResult> Index()
        {
            // Calculate sales (excluding Cancelled)
            var totalSales = await _context.Orders
                .Where(o => o.Status != "Cancelled")
                .SumAsync(o => o.TotalAmount);

            var totalOrdersCount = await _context.Orders.CountAsync();
            var lowStockCount = await _context.Products.Where(p => p.StockQuantity <= 5).CountAsync();
            var unreadMessagesCount = await _context.ContactMessages.Where(m => !m.IsRead).CountAsync();

            var recentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            var lowStockProducts = await _context.Products
                .Where(p => p.StockQuantity <= 5)
                .Take(5)
                .ToListAsync();

            ViewBag.TotalSales = totalSales;
            ViewBag.TotalOrdersCount = totalOrdersCount;
            ViewBag.LowStockCount = lowStockCount;
            ViewBag.UnreadMessagesCount = unreadMessagesCount;
            ViewBag.RecentOrders = recentOrders;
            ViewBag.LowStockProducts = lowStockProducts;

            return View();
        }

        #region Product Management (Admin & Staff)

        // GET: /Admin/Products
        public async Task<IActionResult> Products()
        {
            var products = await _context.Products.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync();
            return View(products);
        }

        // GET: /Admin/CreateProduct
        [HttpGet]
        public IActionResult CreateProduct()
        {
            return View();
        }

        // POST: /Admin/CreateProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product product)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Product created successfully!";
                return RedirectToAction(nameof(Products));
            }
            return View(product);
        }

        // GET: /Admin/EditProduct/{id}
        [HttpGet]
        public async Task<IActionResult> EditProduct(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        // POST: /Admin/EditProduct/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, Product product)
        {
            if (id != product.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Product updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Products));
            }
            return View(product);
        }

        // POST: /Admin/DeleteProduct/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Product deleted successfully!";
            }
            return RedirectToAction(nameof(Products));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        #endregion

        #region Order Management (Admin & Staff)

        // GET: /Admin/Orders
        public async Task<IActionResult> Orders(string statusFilter)
        {
            var ordersQuery = _context.Orders.AsQueryable();

            if (!string.IsNullOrEmpty(statusFilter))
            {
                ordersQuery = ordersQuery.Where(o => o.Status == statusFilter);
                ViewData["CurrentFilter"] = statusFilter;
            }

            var orders = await ordersQuery.OrderByDescending(o => o.OrderDate).ToListAsync();
            return View(orders);
        }

        // GET: /Admin/OrderDetail/{id}
        public async Task<IActionResult> OrderDetail(int? id)
        {
            if (id == null) return NotFound();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (order == null) return NotFound();

            return View(order);
        }

        // POST: /Admin/UpdateOrderStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.Status = status;
            _context.Update(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Order #{orderId} status updated to {status}!";
            return RedirectToAction(nameof(OrderDetail), new { id = orderId });
        }

        #endregion

        #region Contact Messages (Admin & Staff)

        // GET: /Admin/Messages
        public async Task<IActionResult> Messages()
        {
            var messages = await _context.ContactMessages.OrderByDescending(m => m.SubmittedDate).ToListAsync();
            return View(messages);
        }

        // GET: /Admin/MessageDetail/{id}
        public async Task<IActionResult> MessageDetail(int? id)
        {
            if (id == null) return NotFound();

            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null) return NotFound();

            if (!message.IsRead)
            {
                message.IsRead = true;
                _context.Update(message);
                await _context.SaveChangesAsync();
            }

            return View(message);
        }

        // POST: /Admin/DeleteMessage/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMessage(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message != null)
            {
                _context.ContactMessages.Remove(message);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Message deleted successfully!";
            }
            return RedirectToAction(nameof(Messages));
        }

        #endregion

        #region User / Staff Management (Admin Only)

        // GET: /Admin/Users
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Users()
        {
            var users = await _context.UserAccounts.OrderBy(u => u.Role).ThenBy(u => u.Username).ToListAsync();
            return View(users);
        }

        // GET: /Admin/CreateUser
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CreateUser()
        {
            return View();
        }

        // POST: /Admin/CreateUser
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(UserAccount user, string rawPassword)
        {
            if (string.IsNullOrEmpty(rawPassword))
            {
                ModelState.AddModelError("rawPassword", "Password is required");
            }

            if (await _context.UserAccounts.AnyAsync(u => u.Username == user.Username))
            {
                ModelState.AddModelError("Username", "Username already exists");
            }

            if (ModelState.IsValid)
            {
                user.PasswordHash = PasswordHasher.HashPassword(rawPassword);
                user.CreatedDate = DateTime.Now;
                user.IsActive = true;

                _context.Add(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User Account '{user.Username}' ({user.Role}) created successfully!";
                return RedirectToAction(nameof(Users));
            }

            return View(user);
        }

        // GET: /Admin/EditUser/{id}
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> EditUser(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.UserAccounts.FindAsync(id);
            if (user == null) return NotFound();

            return View(user);
        }

        // POST: /Admin/EditUser/{id}
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, UserAccount user, string newPassword)
        {
            if (id != user.Id) return NotFound();

            var dbUser = await _context.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (dbUser == null) return NotFound();

            // Prevent self-disable or self-role change to maintain system access
            var currentUsername = User.Identity.Name;
            if (dbUser.Username == currentUsername)
            {
                if (user.Role != "Admin")
                {
                    ModelState.AddModelError("Role", "You cannot demote your own admin account.");
                }
                if (!user.IsActive)
                {
                    ModelState.AddModelError("IsActive", "You cannot deactivate your own account.");
                }
            }

            if (ModelState.IsValid)
            {
                if (!string.IsNullOrEmpty(newPassword))
                {
                    user.PasswordHash = PasswordHasher.HashPassword(newPassword);
                }
                else
                {
                    user.PasswordHash = dbUser.PasswordHash;
                }

                user.CreatedDate = dbUser.CreatedDate;

                _context.Update(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User Account '{user.Username}' updated successfully!";
                return RedirectToAction(nameof(Users));
            }

            return View(user);
        }

        // POST: /Admin/DeleteUser/{id}
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.UserAccounts.FindAsync(id);
            if (user == null) return NotFound();

            var currentUsername = User.Identity.Name;
            if (user.Username == currentUsername)
            {
                TempData["ErrorMessage"] = "You cannot delete your own logged-in account!";
                return RedirectToAction(nameof(Users));
            }

            _context.UserAccounts.Remove(user);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"User Account '{user.Username}' deleted successfully!";
            return RedirectToAction(nameof(Users));
        }

        #endregion
    }
}
