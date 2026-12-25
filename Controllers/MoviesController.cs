
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

using _89251020140_PhamThiThao.Data;
using _89251020140_PhamThiThao.Models;
using _89251020140_PhamThiThao.Extension;

namespace _89251020140_PhamThiThao.Controllers
{
    public class MoviesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public MoviesController(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            IConfiguration config)
        {
            _context = context;
            _env = env;
            _config = config;
        }

        // Lưu hình ảnh sản phẩm
        private async Task<string> SaveImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return null;

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(ext))
                return null;

            var folder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;

            using var stream = System.IO.File.Create(
                Path.Combine(folder, fileName));

            await file.CopyToAsync(stream);

            return "/images/" + fileName;
        }

        // GET: Movies
        // Trang chủ, tìm kiếm và lọc sản phẩm theo danh mục
        public async Task<IActionResult> Index(int? genreId, string searchString)
        {
            var movies = _context.Movies
                .Include(m => m.GenreObj)
                .AsQueryable();

            // Tìm kiếm theo tên hoặc mô tả sản phẩm
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var keyword = searchString.Trim();

                movies = movies.Where(m =>
                    m.Title.Contains(keyword) ||
                    (m.Summary != null && m.Summary.Contains(keyword))
                );
            }

            // Lọc sản phẩm theo danh mục
            if (genreId.HasValue)
            {
                movies = movies.Where(m => m.GenreID == genreId.Value);
            }

            ViewBag.Genres = await _context.Genres.ToListAsync();
            ViewBag.SearchString = searchString;
            ViewBag.GenreId = genreId;

            return View(await movies.ToListAsync());
        }

        // GET: Movies/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (movie == null)
                return NotFound();

            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create()
        {
            ViewData["GenreID"] = new SelectList(
                _context.Genres, "ID", "Name");

            return View();
        }

        // POST: Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Movie movie)
        {
            if (ModelState.IsValid)
            {
                movie.PicturePath = await SaveImageAsync(movie.PictureUpload)
                    ?? "/images/no-image.jpg";

                _context.Add(movie);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["GenreID"] = new SelectList(
                _context.Genres, "ID", "Name", movie.GenreID);

            return View(movie);
        }

        // GET: Movies/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var movie = await _context.Movies.FindAsync(id);

            if (movie == null)
                return NotFound();

            ViewData["GenreID"] = new SelectList(
                _context.Genres, "ID", "Name", movie.GenreID);

            return View(movie);
        }

        // POST: Movies/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Movie movie)
        {
            if (id != movie.ID)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var newPath = await SaveImageAsync(movie.PictureUpload);

                    if (newPath != null)
                        movie.PicturePath = newPath;
                    else if (string.IsNullOrEmpty(movie.PicturePath))
                        movie.PicturePath = "/images/no-image.jpg";

                    _context.Update(movie);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MovieExists(movie.ID))
                        return NotFound();

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["GenreID"] = new SelectList(
                _context.Genres, "ID", "Name", movie.GenreID);

            return View(movie);
        }

        // GET: Movies/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (movie == null)
                return NotFound();

            return View(movie);
        }

        // POST: Movies/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movies.FindAsync(id);

            if (movie != null)
                _context.Movies.Remove(movie);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool MovieExists(int id)
        {
            return _context.Movies.Any(e => e.ID == id);
        }

        // Thêm sản phẩm vào giỏ hàng hoặc mua ngay
        public ActionResult AddToCart(int id, bool buyNow = false)
        {
            var movie = _context.Movies
                .FirstOrDefault(x => x.ID == id);

            if (movie == null)
                return RedirectToAction("Index");

            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon == null)
                hoaDon = new HoaDon();

            if (hoaDon.ChiTietHoaDons == null)
                hoaDon.ChiTietHoaDons = new List<ChiTietHoaDon>();

            var chiTietHoaDon = hoaDon.ChiTietHoaDons
                .FirstOrDefault(x => x.MaMovie == id);

            if (chiTietHoaDon == null)
            {
                chiTietHoaDon = new ChiTietHoaDon
                {
                    MaMovie = id,
                    MovieObj = movie,
                    SoLuong = 1
                };

                hoaDon.ChiTietHoaDons.Add(chiTietHoaDon);
            }
            else
            {
                chiTietHoaDon.MovieObj = movie;
                chiTietHoaDon.SoLuong++;
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons
                .Where(x => x.MovieObj != null)
                .Sum(x => x.SoLuong * x.MovieObj.Price);

            HttpContext.Session.Set("HoaDon", hoaDon);

            if (buyNow)
                return RedirectToAction("Checkout");

            return View(hoaDon);
        }

        // GET: Movies/Cart
        // Xem giỏ hàng
        public async Task<IActionResult> Cart()
        {
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon == null || hoaDon.ChiTietHoaDons == null)
                hoaDon = new HoaDon();

            foreach (var item in hoaDon.ChiTietHoaDons)
            {
                item.MovieObj = await _context.Movies
                    .FirstOrDefaultAsync(m => m.ID == item.MaMovie);
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons
                .Where(x => x.MovieObj != null)
                .Sum(x => x.SoLuong * x.MovieObj.Price);

            HttpContext.Session.Set("HoaDon", hoaDon);

            return View("AddToCart", hoaDon);
        }

        // Xóa sản phẩm khỏi giỏ hàng
        public ActionResult RemoveFromCart(int maMovies)
        {
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon == null)
                hoaDon = new HoaDon();

            if (hoaDon.ChiTietHoaDons == null)
                hoaDon.ChiTietHoaDons = new List<ChiTietHoaDon>();

            var chiTietHoaDon = hoaDon.ChiTietHoaDons
                .FirstOrDefault(x => x.MaMovie == maMovies);

            if (chiTietHoaDon != null)
                hoaDon.ChiTietHoaDons.Remove(chiTietHoaDon);

            hoaDon.TongTien = hoaDon.ChiTietHoaDons
                .Where(x => x.MovieObj != null)
                .Sum(x => x.SoLuong * x.MovieObj.Price);

            HttpContext.Session.Set("HoaDon", hoaDon);

            return View("AddToCart", hoaDon);
        }

        // GET: Movies/Checkout
        public ActionResult Checkout()
        {
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon == null || hoaDon.ChiTietHoaDons == null
                || hoaDon.ChiTietHoaDons.Count == 0)
            {
                return RedirectToAction("Index");
            }

            return View(new ShippingDetail());
        }

        // POST: Movies/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Checkout(ShippingDetail detail)
        {
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon == null || hoaDon.ChiTietHoaDons == null
                || hoaDon.ChiTietHoaDons.Count == 0)
            {
                ModelState.AddModelError(
                    "",
                    "Giỏ hàng của bạn đang trống."
                );
            }

            if (ModelState.IsValid)
            {
                var order = new HoaDon
                {
                    NgayLap = DateTime.Now,
                    TongTien = hoaDon.TongTien
                };

                foreach (var ct in hoaDon.ChiTietHoaDons)
                {
                    order.ChiTietHoaDons.Add(new ChiTietHoaDon
                    {
                        MaMovie = ct.MaMovie,
                        SoLuong = ct.SoLuong
                    });
                }

                detail.DeliveryDate = DateTime.Now;

                _context.HoaDons.Add(order);
                _context.ShippingDetails.Add(detail);

                await _context.SaveChangesAsync();

                // Tạo nội dung email
                var enc = new Func<string, string>(
                    System.Net.WebUtility.HtmlEncode);

                var body = new StringBuilder()
                    .AppendLine("<h3>New order submitted</h3>")
                    .AppendLine("<hr />")
                    .AppendLine("<p>Order items:</p><ul>");

                foreach (var ct in hoaDon.ChiTietHoaDons)
                {
                    var movie = await _context.Movies
                        .FirstOrDefaultAsync(m => m.ID == ct.MaMovie);

                    if (movie == null)
                        continue;

                    var subtotal = movie.Price * ct.SoLuong;

                    body.AppendLine(
                        $"<li>{ct.SoLuong} x {enc(movie.Title)} - {subtotal:N0}</li>");
                }

                body.AppendLine("</ul>")
                    .AppendLine($"<p>Total: {hoaDon.TongTien:N0}</p>")
                    .AppendLine("<hr />")
                    .AppendLine($"<p>Customer: {enc(detail.Name)}<br />")
                    .AppendLine($"Address: {enc(detail.Address)}<br />")
                    .AppendLine($"Phone: {enc(detail.Mobile)}</p>");

                // Gửi email nếu đã cấu hình Gmail
                var gmail = _config["Email:Address"];
                var appPassword = _config["Email:AppPassword"];

                if (!string.IsNullOrWhiteSpace(gmail)
                    && !string.IsNullOrWhiteSpace(appPassword))
                {
                    try
                    {
                        await EmailServiceNew.SendMailGoogleSmtp(
                            gmail,
                            detail.Email,
                            "New order submitted!",
                            body.ToString(),
                            gmail,
                            appPassword);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Email error: " + ex.Message);
                    }
                }

                HttpContext.Session.Remove("HoaDon");

                return View("CheckoutCompleted");
            }

            return View(detail);
        }
    }
}
