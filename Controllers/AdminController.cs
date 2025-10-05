using HealthTrack.Data;
using HealthTrack.Models.Entities;
using HealthTrack.Models.ViewModels;
using HealthTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthTrack.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, INotificationService notificationService)
        {
            _userManager = userManager;
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "لوحة تحكم المدير";
            
            var stats = new
            {
                TotalUsers = await _userManager.Users.CountAsync(),
                TotalEmployees = await _userManager.GetUsersInRoleAsync("Employee"),
                TotalPatients = await _userManager.GetUsersInRoleAsync("Patient"),
                PendingApprovals = await _userManager.Users.Where(u => !u.IsApproved).CountAsync(),
                TotalMedicalRecords = await _context.MedicalRecords.CountAsync()
            };

            ViewBag.Stats = stats;
            return View();
        }

        [HttpGet]
        public IActionResult CreateEmployee()
        {
            ViewData["Title"] = "إضافة موظف جديد";
            return View(new CreateEmployeeViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmployee(CreateEmployeeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "إضافة موظف جديد";
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم بالفعل");
                ViewData["Title"] = "إضافة موظف جديد";
                return View(model);
            }

            var existingNationalId = await _userManager.Users.FirstOrDefaultAsync(u => u.NationalId == model.NationalId);
            if (existingNationalId != null)
            {
                ModelState.AddModelError("NationalId", "رقم الهوية مستخدم بالفعل");
                ViewData["Title"] = "إضافة موظف جديد";
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                FatherName = model.FatherName,
                LastName = model.LastName,
                NationalId = model.NationalId,
                PhoneNumber = model.PhoneNumber,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Address = model.Address,
                MaritalStatus = model.MaritalStatus,
                IsActive = true,
                IsApproved = model.ActivateImmediately,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity!.Name
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Employee");
                TempData["SuccessMessage"] = "تم إنشاء حساب الموظف بنجاح";
                return RedirectToAction("ManageUsers");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            ViewData["Title"] = "إضافة موظف جديد";
            return View(model);
        }

        public async Task<IActionResult> ManageUsers(string role = "All", int page = 1, int pageSize = 10)
        {
            ViewData["Title"] = "إدارة المستخدمين";
            
            var query = _userManager.Users.AsQueryable();

            if (role != "All")
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role);
                var userIds = usersInRole.Select(u => u.Id).ToList();
                query = query.Where(u => userIds.Contains(u.Id));
            }

            var totalUsers = await query.CountAsync();
            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var usersWithRoles = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var user in users)
            {
                var userRoles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add((user, userRoles));
            }

            ViewBag.UsersWithRoles = usersWithRoles;
            ViewBag.CurrentRole = role;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalUsers / pageSize);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "المستخدم غير موجود";
                return RedirectToAction("ManageUsers");
            }

            user.IsActive = !user.IsActive;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = User.Identity!.Name;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = user.IsActive ? "تم تفعيل المستخدم بنجاح" : "تم تعطيل المستخدم بنجاح";
            }
            else
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث حالة المستخدم";
            }

            return RedirectToAction("ManageUsers");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "المستخدم غير موجود";
                return RedirectToAction("ManageUsers");
            }

            user.IsApproved = true;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = User.Identity!.Name;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                // إرسال إشعار الموافقة
                await _notificationService.SendApprovalNotificationAsync(user.Id);
                TempData["SuccessMessage"] = "تم الموافقة على المستخدم بنجاح";
            }
            else
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء الموافقة على المستخدم";
            }

            return RedirectToAction("ManageUsers");
        }

        public async Task<IActionResult> MedicalRecords(int page = 1, int pageSize = 10)
        {
            ViewData["Title"] = "مراجعة السجلات الطبية";

            var totalRecords = await _context.MedicalRecords.CountAsync();
            var records = await _context.MedicalRecords
                .Include(m => m.Patient)
                .OrderByDescending(m => m.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Records = records;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

            return View();
        }

        public async Task<IActionResult> PendingApprovals(int page = 1, int pageSize = 10)
        {
            ViewData["Title"] = "طلبات الموافقة";

            var pendingUsers = await _userManager.Users
                .Where(u => !u.IsApproved)
                .OrderBy(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalPending = await _userManager.Users.Where(u => !u.IsApproved).CountAsync();

            var usersWithRoles = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var user in pendingUsers)
            {
                var userRoles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add((user, userRoles));
            }

            ViewBag.UsersWithRoles = usersWithRoles;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalPending / pageSize);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkApprove(string[] userIds)
        {
            if (userIds == null || !userIds.Any())
            {
                TempData["ErrorMessage"] = "لم يتم تحديد أي مستخدمين";
                return RedirectToAction("PendingApprovals");
            }

            int approvedCount = 0;
            foreach (var userId in userIds)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null && !user.IsApproved)
                {
                    user.IsApproved = true;
                    user.UpdatedAt = DateTime.UtcNow;
                    user.UpdatedBy = User.Identity!.Name;

                    var result = await _userManager.UpdateAsync(user);
                    if (result.Succeeded)
                    {
                        approvedCount++;
                    }
                }
            }

            TempData["SuccessMessage"] = $"تم الموافقة على {approvedCount} مستخدم بنجاح";
            return RedirectToAction("PendingApprovals");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectUser(string userId, string reason = "")
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "المستخدم غير موجود";
                return RedirectToAction("PendingApprovals");
            }

            // يمكن إضافة نظام إشعارات هنا لإبلاغ المستخدم بسبب الرفض
            user.IsActive = false;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = User.Identity!.Name;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "تم رفض طلب المستخدم";
            }
            else
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء رفض الطلب";
            }

            return RedirectToAction("PendingApprovals");
        }

        // Employee Features for Admin

        [HttpGet]
        public IActionResult RegisterPatient()
        {
            ViewData["Title"] = "تسجيل مريض جديد (مدير)";
            return View("~/Views/Admin/RegisterPatient.cshtml", new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterPatient(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "تسجيل مريض جديد (مدير)";
                return View("~/Views/Admin/RegisterPatient.cshtml", model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم بالفعل");
                ViewData["Title"] = "تسجيل مريض جديد (مدير)";
                return View("~/Views/Admin/RegisterPatient.cshtml", model);
            }

            var existingNationalId = await _userManager.Users.FirstOrDefaultAsync(u => u.NationalId == model.NationalId);
            if (existingNationalId != null)
            {
                ModelState.AddModelError("NationalId", "رقم الهوية مستخدم بالفعل");
                ViewData["Title"] = "تسجيل مريض جديد (مدير)";
                return View("~/Views/Admin/RegisterPatient.cshtml", model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                FatherName = model.FatherName,
                LastName = model.LastName,
                NationalId = model.NationalId,
                PhoneNumber = model.PhoneNumber,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Address = model.Address,
                MaritalStatus = model.MaritalStatus,
                IsActive = true,
                IsApproved = true, // المدير يمكنه تفعيل المرضى مباشرة
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity!.Name
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Patient");

                // إضافة معلومات التأمين إذا كانت متوفرة
                if (!string.IsNullOrEmpty(model.InsuranceCompany) && !string.IsNullOrEmpty(model.PolicyNumber))
                {
                    var insuranceInfo = new InsuranceInfo
                    {
                        PatientId = user.Id,
                        InsuranceCompany = model.InsuranceCompany,
                        PolicyNumber = model.PolicyNumber,
                        GroupNumber = model.GroupNumber,
                        ExpiryDate = model.InsuranceExpiryDate,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = User.Identity!.Name!
                    };

                    _context.InsuranceInfos.Add(insuranceInfo);
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "تم تسجيل المريض بنجاح بواسطة المدير";
                return RedirectToAction("PatientsList");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            ViewData["Title"] = "تسجيل مريض جديد (مدير)";
            return View("~/Views/Admin/RegisterPatient.cshtml", model);
        }

        public async Task<IActionResult> PatientsList(int page = 1, int pageSize = 10)
        {
            ViewData["Title"] = "قائمة المرضى (مدير)";

            var patients = await _userManager.GetUsersInRoleAsync("Patient");
            var totalPatients = patients.Count;

            var paginatedPatients = patients
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Patients = paginatedPatients;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalPatients / pageSize);

            return View("~/Views/Admin/PatientsList.cshtml");
        }

        [HttpGet]
        public async Task<IActionResult> CreateMedicalRecord(string patientId)
        {
            var patient = await _userManager.FindByIdAsync(patientId);
            if (patient == null)
            {
                TempData["ErrorMessage"] = "المريض غير موجود";
                return RedirectToAction("PatientsList");
            }

            ViewData["Title"] = $"إنشاء سجل طبي - {patient.FullName} (مدير)";
            ViewBag.Patient = patient;

            var model = new MedicalRecord { PatientId = patientId };
            return View("~/Views/Admin/CreateMedicalRecord.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMedicalRecord(MedicalRecord model)
        {
            if (!ModelState.IsValid)
            {
                var patient = await _userManager.FindByIdAsync(model.PatientId);
                ViewData["Title"] = $"إنشاء سجل طبي - {patient?.FullName} (مدير)";
                ViewBag.Patient = patient;
                return View("~/Views/Admin/CreateMedicalRecord.cshtml", model);
            }

            model.CreatedAt = DateTime.UtcNow;
            model.CreatedBy = User.Identity!.Name!;

            _context.MedicalRecords.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم إنشاء السجل الطبي بنجاح بواسطة المدير";
            return RedirectToAction("ViewMedicalRecord", new { id = model.Id });
        }

        public async Task<IActionResult> ViewMedicalRecord(int id)
        {
            var record = await _context.MedicalRecords
                .Include(m => m.Patient)
                .Include(m => m.MedicalVisits)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (record == null)
            {
                TempData["ErrorMessage"] = "السجل الطبي غير موجود";
                return RedirectToAction("PatientsList");
            }

            ViewData["Title"] = $"السجل الطبي - {record.Patient.FullName} (مدير)";
            return View("~/Views/Admin/ViewMedicalRecord.cshtml", record);
        }

        [HttpGet]
        public async Task<IActionResult> AddMedicalVisit(int recordId)
        {
            var record = await _context.MedicalRecords
                .Include(m => m.Patient)
                .FirstOrDefaultAsync(m => m.Id == recordId);

            if (record == null)
            {
                TempData["ErrorMessage"] = "السجل الطبي غير موجود";
                return RedirectToAction("PatientsList");
            }

            ViewData["Title"] = $"إضافة زيارة طبية - {record.Patient.FullName} (مدير)";
            ViewBag.Record = record;

            var model = new MedicalVisit
            {
                MedicalRecordId = recordId,
                VisitDate = DateTime.Now
            };
            return View("~/Views/Admin/AddMedicalVisit.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMedicalVisit(MedicalVisit model)
        {
            if (!ModelState.IsValid)
            {
                var record = await _context.MedicalRecords
                    .Include(m => m.Patient)
                    .FirstOrDefaultAsync(m => m.Id == model.MedicalRecordId);

                ViewData["Title"] = $"إضافة زيارة طبية - {record?.Patient.FullName} (مدير)";
                ViewBag.Record = record;
                return View("~/Views/Admin/AddMedicalVisit.cshtml", model);
            }

            model.CreatedAt = DateTime.UtcNow;
            model.CreatedBy = User.Identity!.Name!;

            _context.MedicalVisits.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم إضافة الزيارة الطبية بنجاح بواسطة المدير";
            return RedirectToAction("ViewMedicalRecord", new { id = model.MedicalRecordId });
        }
    }
}
