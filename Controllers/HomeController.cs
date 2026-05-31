using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SweetTreatsBakery.Data;
using SweetTreatsBakery.Models;

namespace SweetTreatsBakery.Controllers
{
    public class HomeController : Controller
    {
        private readonly BakeryDbContext _context;

        public HomeController(BakeryDbContext context)
        {
            _context = context;
        }

        // GET: /Home/Index
        public async Task<IActionResult> Index()
        {
            var featuredProducts = await _context.Products
                .Where(p => p.IsFeatured && p.StockQuantity > 0)
                .Take(4)
                .ToListAsync();

            return View(featuredProducts);
        }

        // GET: /Home/Catalog
        public async Task<IActionResult> Catalog(string category, string searchString)
        {
            var productsQuery = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                productsQuery = productsQuery.Where(p => p.Category == category);
                ViewData["CurrentCategory"] = category;
            }

            if (!string.IsNullOrEmpty(searchString))
            {
                productsQuery = productsQuery.Where(p => p.Name.Contains(searchString) || p.Description.Contains(searchString));
                ViewData["SearchString"] = searchString;
            }

            var products = await productsQuery.ToListAsync();
            
            // Send unique categories for the filters UI
            ViewBag.Categories = await _context.Products.Select(p => p.Category).Distinct().ToListAsync();

            return View(products);
        }

        // GET: /Home/Detail/{id}
        public async Task<IActionResult> Detail(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: /Home/Contact
        public IActionResult Contact()
        {
            return View();
        }

        // POST: /Home/Contact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact([Bind("SenderName,SenderEmail,Subject,Message")] ContactMessage contactMessage)
        {
            if (ModelState.IsValid)
            {
                contactMessage.SubmittedDate = DateTime.Now;
                contactMessage.IsRead = false;

                _context.Add(contactMessage);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(ContactSuccess));
            }
            return View(contactMessage);
        }

        // GET: /Home/ContactSuccess
        public IActionResult ContactSuccess()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
