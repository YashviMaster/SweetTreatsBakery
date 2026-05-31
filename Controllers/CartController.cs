using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SweetTreatsBakery.Data;
using SweetTreatsBakery.Helpers;
using SweetTreatsBakery.Models;

namespace SweetTreatsBakery.Controllers
{
    public class CartController : Controller
    {
        private readonly BakeryDbContext _context;
        private readonly PaymentSettings _paymentSettings;
        private const string CartSessionKey = "Cart";

        public CartController(BakeryDbContext context, IOptions<PaymentSettings> paymentSettings)
        {
            _context = context;
            _paymentSettings = paymentSettings.Value;
        }

        // GET: /Cart
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            if (product.StockQuantity <= 0)
            {
                TempData["ErrorMessage"] = $"{product.Name} is currently out of stock!";
                return RedirectToAction("Catalog", "Home");
            }

            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(i => i.ProductId == productId);

            int currentQtyInCart = cartItem?.Quantity ?? 0;
            int totalRequested = currentQtyInCart + quantity;

            if (totalRequested > product.StockQuantity)
            {
                TempData["ErrorMessage"] = $"Sorry, only {product.StockQuantity} of {product.Name} are in stock. You already have {currentQtyInCart} in your cart.";
                return RedirectToAction("Detail", "Home", new { id = productId });
            }

            if (cartItem == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity,
                    ImageUrl = product.ImageUrl
                });
            }
            else
            {
                cartItem.Quantity += quantity;
            }

            SaveCart(cart);
            TempData["SuccessMessage"] = $"{product.Name} added to cart!";
            return RedirectToAction("Index");
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            if (quantity <= 0)
            {
                return RedirectToAction("RemoveFromCart", new { productId });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null) return NotFound();

            if (quantity > product.StockQuantity)
            {
                TempData["ErrorMessage"] = $"Only {product.StockQuantity} of {product.Name} are available.";
                return RedirectToAction("Index");
            }

            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(i => i.ProductId == productId);

            if (cartItem != null)
            {
                cartItem.Quantity = quantity;
                SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        // GET: /Cart/RemoveFromCart
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(i => i.ProductId == productId);

            if (cartItem != null)
            {
                cart.Remove(cartItem);
                SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        // GET: /Cart/Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Index");
            }

            var model = new CheckoutViewModel();

            // Pre-fill user data if authenticated
            if (User.Identity.IsAuthenticated)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                {
                    var user = await _context.UserAccounts.FindAsync(userId);
                    if (user != null)
                    {
                        model.CustomerName = user.FullName;
                        model.CustomerEmail = user.Email;
                        model.CustomerPhone = user.Phone;
                        model.DeliveryAddress = user.Address;
                    }
                }
            }

            ViewBag.Cart = cart;
            ViewBag.PaymentSettings = _paymentSettings;
            ViewBag.OrderTotal = cart.Sum(i => i.Total);
            return View(model);
        }

        // POST: /Cart/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Index");
            }

            var orderTotal = cart.Sum(i => i.Total);

            if (ModelState.IsValid)
            {
                // Double check stock quantity before placing the order
                foreach (var item in cart)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null || product.StockQuantity < item.Quantity)
                    {
                        ModelState.AddModelError(string.Empty, $"Product {item.ProductName} does not have sufficient stock. Only {product?.StockQuantity ?? 0} left.");
                        ViewBag.Cart = cart;
                        ViewBag.PaymentSettings = _paymentSettings;
                        ViewBag.OrderTotal = orderTotal;
                        return View(model);
                    }
                }

                var paymentResult = PaymentProcessor.Process(model, orderTotal);
                if (!paymentResult.Success)
                {
                    ModelState.AddModelError(string.Empty, paymentResult.ErrorMessage);
                    ViewBag.Cart = cart;
                    ViewBag.PaymentSettings = _paymentSettings;
                    ViewBag.OrderTotal = orderTotal;
                    return View(model);
                }

                using (var transaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        int? customerId = null;
                        if (User.Identity.IsAuthenticated)
                        {
                            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                            {
                                customerId = userId;
                            }
                        }

                        var order = model.ToOrder(customerId, orderTotal, paymentResult.PaymentStatus, paymentResult.PaymentReference);

                        _context.Orders.Add(order);
                        await _context.SaveChangesAsync();

                        foreach (var item in cart)
                        {
                            var orderItem = new OrderItem
                            {
                                OrderId = order.Id,
                                ProductId = item.ProductId,
                                Quantity = item.Quantity,
                                UnitPrice = item.Price
                            };
                            _context.OrderItems.Add(orderItem);

                            // Decrement stock
                            var product = await _context.Products.FindAsync(item.ProductId);
                            product.StockQuantity -= item.Quantity;
                            _context.Products.Update(product);
                        }

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        // Clear shopping cart session
                        HttpContext.Session.Remove(CartSessionKey);

                        TempData["PaymentMessage"] = model.PaymentMethod == PaymentMethods.Cod
                            ? "Your order is confirmed. Pay when your delivery arrives."
                            : "Payment verified successfully. Your order is confirmed.";

                        return RedirectToAction("OrderSuccess", new { id = order.Id });
                    }
                    catch (Exception)
                    {
                        await transaction.RollbackAsync();
                        ModelState.AddModelError(string.Empty, "An error occurred while processing your order. Please try again.");
                    }
                }
            }

            ViewBag.Cart = cart;
            ViewBag.PaymentSettings = _paymentSettings;
            ViewBag.OrderTotal = orderTotal;
            return View(model);
        }

        // GET: /Cart/OrderSuccess/{id}
        public async Task<IActionResult> OrderSuccess(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        private List<CartItem> GetCart()
        {
            return HttpContext.Session.GetObjectFromJson<List<CartItem>>(CartSessionKey) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetObjectAsJson(CartSessionKey, cart);
        }
    }
}
