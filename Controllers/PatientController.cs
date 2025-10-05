using HealthTrack.Data;
using HealthTrack.Models.Entities;
using HealthTrack.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Controllers
{
    [Authorize(Roles = "Patient")]
    public class PatientController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public PatientController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "لوحة تحكم المريض";
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var medicalRecords = await _context.MedicalRecords
                .Where(m => m.PatientId == user.Id)
                .CountAsync();

            var lastVisit = await _context.MedicalVisits
                .Include(v => v.MedicalRecord)
                .Where(v => v.MedicalRecord.PatientId == user.Id)
                .OrderByDescending(v => v.VisitDate)
                .FirstOrDefaultAsync();

            var insuranceInfo = await _context.InsuranceInfos
                .Where(i => i.PatientId == user.Id && i.IsActive)
                .FirstOrDefaultAsync();

            ViewBag.User = user;
            ViewBag.MedicalRecordsCount = medicalRecords;
            ViewBag.LastVisit = lastVisit;
            ViewBag.InsuranceInfo = insuranceInfo;

            return View();
        }

        public async Task<IActionResult> Profile()
        {
            ViewData["Title"] = "الملف الشخصي";
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var insuranceInfo = await _context.InsuranceInfos
                .Where(i => i.PatientId == user.Id && i.IsActive)
                .FirstOrDefaultAsync();

            ViewBag.User = user;
            ViewBag.InsuranceInfo = insuranceInfo;

            return View();
        }

        public async Task<IActionResult> MedicalRecords()
        {
            ViewData["Title"] = "سجلاتي الطبية";
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var records = await _context.MedicalRecords
                .Where(m => m.PatientId == user.Id)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

            return View(records);
        }

        public async Task<IActionResult> ViewMedicalRecord(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var record = await _context.MedicalRecords
                .Include(m => m.MedicalVisits.OrderByDescending(v => v.VisitDate))
                .FirstOrDefaultAsync(m => m.Id == id && m.PatientId == user.Id);

            if (record == null)
            {
                TempData["ErrorMessage"] = "السجل الطبي غير موجود";
                return RedirectToAction("MedicalRecords");
            }

            ViewData["Title"] = "تفاصيل السجل الطبي";
            return View(record);
        }

        public async Task<IActionResult> MedicalVisits()
        {
            ViewData["Title"] = "زياراتي الطبية";
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var visits = await _context.MedicalVisits
                .Include(v => v.MedicalRecord)
                .Where(v => v.MedicalRecord.PatientId == user.Id)
                .OrderByDescending(v => v.VisitDate)
                .ToListAsync();

            return View(visits);
        }

        public async Task<IActionResult> ViewMedicalVisit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var visit = await _context.MedicalVisits
                .Include(v => v.MedicalRecord)
                .FirstOrDefaultAsync(v => v.Id == id && v.MedicalRecord.PatientId == user.Id);

            if (visit == null)
            {
                TempData["ErrorMessage"] = "الزيارة الطبية غير موجودة";
                return RedirectToAction("MedicalVisits");
            }

            ViewData["Title"] = "تفاصيل الزيارة الطبية";
            return View(visit);
        }
    }
}
