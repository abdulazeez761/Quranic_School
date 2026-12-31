using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.DTOs;
using Hafiz.DTOs.Matn;
using Hafiz.Common.Helper;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hafiz.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class SanadController : Controller
{
    private readonly ISanadSessionService _sessionService;
    private readonly ISanadTrackService _trackService;
    private readonly ISanadChainService _chainService;
    private readonly ISanadEvaluationService _evaluationService;
    private readonly IStudentSanadService _studentSanadService;
    private readonly IQuranRiwayaService _riwayaService;
    private readonly IClassService _classService;
    private readonly ITeacherService _teacherService;
    private readonly IStudentService _studentService;
    private readonly IUserRepository _userRepository;
    private readonly IMatnAssignmentService _matnAssignmentService;
    private readonly IStudentMatnProgressService _studentMatnProgressService;

    public SanadController(
        ISanadSessionService sessionService,
        ISanadTrackService trackService,
        ISanadChainService chainService,
        ISanadEvaluationService evaluationService,
        IStudentSanadService studentSanadService,
        IQuranRiwayaService riwayaService,
        IClassService classService,
        ITeacherService teacherService,
        IStudentService studentService,
        IUserRepository userRepository,
        IMatnAssignmentService matnAssignmentService,
        IStudentMatnProgressService studentMatnProgressService)
    {
        _sessionService = sessionService;
        _trackService = trackService;
        _chainService = chainService;
        _evaluationService = evaluationService;
        _studentSanadService = studentSanadService;
        _riwayaService = riwayaService;
        _classService = classService;
        _teacherService = teacherService;
        _studentService = studentService;
        _userRepository = userRepository;
        _matnAssignmentService = matnAssignmentService;
        _studentMatnProgressService = studentMatnProgressService;
    }

    private Guid GetTeacherId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return claim != null && Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }

    private async Task<Guid?> GetInstituteIdAsync(Guid teacherId)
    {
        var claim = User.FindFirstValue("InstituteId");
        if (Guid.TryParse(claim, out var id))
            return id;

        if (teacherId != Guid.Empty)
        {
            var user = await _userRepository.GetByIdAsync(teacherId);
            return user?.InstituteId;
        }

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? classId)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return RedirectToAction("Index", "Home");

        // Determine selected class
        Guid? selectedClass = classId;
        if (!selectedClass.HasValue)
        {
            var cookie = Request.Cookies["selectedClassId"];
            if (!string.IsNullOrEmpty(cookie) && Guid.TryParse(cookie, out var parsed))
                selectedClass = parsed;
        }

        var allTeacherClasses = await _teacherService.GetTeacherClasses(teacherId);
        var teacherClasses = (allTeacherClasses ?? new List<Hafiz.Models.Class>())
            .Where(c => c.InstituteId == instituteId.Value)
            .ToList();

        // Filter or prioritize Sanad/Ijaza classes
        var sanadClasses = teacherClasses
            .Where(c => c.StudyProgram?.Type.GetWorkflow() == ClassWorkflow.Sanad)
            .ToList();

        if (!selectedClass.HasValue && sanadClasses.Any())
            selectedClass = sanadClasses.First().Id;
        else if (!selectedClass.HasValue && teacherClasses.Any())
            selectedClass = teacherClasses.First().Id;

        ViewBag.TeacherClasses = sanadClasses.Any() ? sanadClasses : teacherClasses;
        ViewBag.SelectedClassId = selectedClass;
        ViewBag.ClassWorkflow = ClassWorkflow.Sanad;
        ViewBag.IsSanadClass = true;

        if (!selectedClass.HasValue)
        {
            ViewBag.Students = new List<Hafiz.Models.Student>();
            ViewBag.Tracks = new Dictionary<Guid, SanadTrackSummaryDto>();
            ViewBag.TodaySessions = new Dictionary<Guid, SanadSessionDto>();
            ViewBag.AvailableRiwayat = await _riwayaService.GetAllAvailableAsync(instituteId.Value);
            return View();
        }

        Response.Cookies.Append("selectedClassId", selectedClass.Value.ToString(), new Microsoft.AspNetCore.Http.CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax
        });

        var cls = await _classService.GetClassById(selectedClass.Value, instituteId.Value);
        ViewBag.ClassName = cls?.Name ?? "حلقة الإسناد";
        ViewBag.ProgramType = cls?.ProgramType;

        var students = (await _studentService.GetStudentsByClassID(selectedClass.Value))
            .Where(s => s.StudentInfo?.InstituteId == instituteId.Value)
            .ToList();
        ViewBag.Students = students;

        var allClassStudents = students.Select(s => new
        {
            id = s.UserId,
            name = $"{s.StudentInfo?.FirstName} {s.StudentInfo?.SecondName}".Trim(),
            initials = !string.IsNullOrWhiteSpace(s.StudentInfo?.FirstName)
                ? s.StudentInfo.FirstName.Substring(0, 1)
                : "ط",
            level = s.TajwidLevel.ToString()
        }).ToList();
        ViewBag.AllClassStudents = allClassStudents;

        var tracks = await _trackService.GetClassTracksAsync(selectedClass.Value);
        var tracksByStudent = tracks
            .GroupBy(t => t.StudentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.StartedAt).First());
        ViewBag.Tracks = tracksByStudent;

        // Today's sessions
        var today = DateTime.Today;
        var todaySessions = await _sessionService.GetSessionsByClassIdAsync(selectedClass.Value, today, today.AddDays(1));
        var todaySessionsByStudent = todaySessions
            .GroupBy(s => s.StudentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.AssignedDate).First());
        ViewBag.TodaySessions = todaySessionsByStudent;

        ViewBag.AvailableRiwayat = await _riwayaService.GetAllAvailableAsync(instituteId.Value);
        ViewBag.TeacherChains = await _chainService.GetTeacherChainsAsync(teacherId, instituteId.Value);

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetStudentSanadContext(Guid studentId, Guid? classId)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return Json(StudentSanadContextDto.Fail("غير مصرح: تعذر تحديد المركز"));

        var targetClassId = classId;
        if (!targetClassId.HasValue || targetClassId == Guid.Empty)
        {
            var cookie = Request.Cookies["selectedClassId"];
            if (!string.IsNullOrEmpty(cookie) && Guid.TryParse(cookie, out var parsed))
                targetClassId = parsed;
        }

        if (!targetClassId.HasValue)
            return Json(StudentSanadContextDto.Fail("يرجى اختيار الحلقة"));

        var context = await _sessionService.GetStudentSanadContextAsync(studentId, targetClassId.Value);
        return Json(context);
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> RecordSessions([FromBody] RecordSanadSessionsDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح: تعذر تحديد المركز" });

        if (dto.ClassId == Guid.Empty)
        {
            var cookie = Request.Cookies["selectedClassId"];
            if (!string.IsNullOrEmpty(cookie) && Guid.TryParse(cookie, out var parsed))
                dto.ClassId = parsed;
        }

        dto.AssignedDate = Hafiz.Web.Helpers.TimeZoneHelper.GetUserNow(HttpContext);

        var (success, message, warning, session) = await _sessionService.RecordSessionAsync(dto, teacherId, instituteId.Value);
        if (!success)
            return BadRequest(new { success = false, message, warning });

        return Ok(new
        {
            success = true,
            message,
            warning,
            sessionId = session?.Id
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> StartTrack([FromBody] StartSanadTrackDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح: تعذر تحديد المركز" });

        if (dto.ClassId == Guid.Empty)
        {
            var cookie = Request.Cookies["selectedClassId"];
            if (!string.IsNullOrEmpty(cookie) && Guid.TryParse(cookie, out var parsed))
                dto.ClassId = parsed;
        }

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return BadRequest(new { success = false, message = string.IsNullOrEmpty(errors) ? "بيانات غير مكتملة" : errors });
        }

        var (success, message, track) = await _trackService.StartTrackAsync(dto, teacherId, instituteId.Value);
        if (!success)
            return BadRequest(new { success = false, message });

        return Ok(new { success = true, message, trackId = track?.Id });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> PauseTrack(Guid trackId, [FromForm] string reason)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _trackService.PauseTrackAsync(trackId, reason, teacherId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ResumeTrack(Guid trackId)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _trackService.ResumeTrackAsync(trackId, teacherId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> WithdrawTrack(Guid trackId, [FromForm] string reason)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _trackService.WithdrawTrackAsync(trackId, reason, teacherId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpGet]
    public async Task<IActionResult> TrackDetails(Guid? trackId = null, Guid? studentId = null)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return Unauthorized(new { success = false, message = "غير مصرح" });

        SanadTrackSummaryDto? summary = null;
        if (trackId.HasValue && trackId.Value != Guid.Empty)
        {
            summary = await _trackService.GetTrackSummaryAsync(trackId.Value);
            if (summary != null)
                studentId ??= summary.StudentId;
        }

        // If trackId was not found or not passed, but trackId was actually a studentId passed by accident
        if (summary == null && trackId.HasValue && !studentId.HasValue)
        {
            var studentCheck = await _studentService.GetStudentByIdAsync(trackId.Value, instituteId.Value);
            if (studentCheck != null)
            {
                studentId = trackId.Value;
                trackId = null;
            }
        }

        if ((!studentId.HasValue || studentId.Value == Guid.Empty) && summary == null)
            return NotFound(new { success = false, message = "المسار أو الطالب غير موجود" });

        // Load student tracks
        var tracks = studentId.HasValue
            ? (await _trackService.GetStudentTracksAsync(studentId.Value)).ToList()
            : new List<SanadTrackSummaryDto>();

        if (summary == null && tracks.Any())
            summary = tracks.OrderByDescending(t => t.StartedAt).FirstOrDefault();

        // Sanad Sessions and Evaluations
        var sessions = new List<SanadSessionDto>();
        var evaluations = new List<SanadEvaluationDto>();

        if (summary != null)
        {
            sessions = await _sessionService.GetSessionsByTrackIdAsync(summary.Id);
            evaluations = await _evaluationService.GetEvaluationsByTrackIdAsync(summary.Id);
        }
        else if (tracks.Any())
        {
            foreach (var t in tracks)
            {
                sessions.AddRange(await _sessionService.GetSessionsByTrackIdAsync(t.Id));
                evaluations.AddRange(await _evaluationService.GetEvaluationsByTrackIdAsync(t.Id));
            }
        }

        // Student details
        var student = studentId.HasValue ? await _studentService.GetStudentByIdAsync(studentId.Value, instituteId.Value) : null;
        var studentName = student != null
            ? $"{student.StudentInfo?.FirstName} {student.StudentInfo?.SecondName}".Trim()
            : summary?.StudentName ?? "طالب";

        // Quran wirds
        var wirdsList = new List<object>();
        if (studentId.HasValue)
        {
            try
            {
                var studentWirds = await _studentService.GetStudentWirdsAsync(studentId.Value);
                if (studentWirds != null)
                {
                    wirdsList = studentWirds
                        .OrderByDescending(w => w.AssignedDate)
                        .Select(w => (object)new
                        {
                            id = w.Id,
                            studentId = w.StudentId,
                            type = (int)w.Type,
                            typeName = Formatting.GetLocalizedAssignmentTypeName(w.Type),
                            amount = w.Amount,
                            amountUnit = (int?)w.AmountUnit,
                            amountUnitName = w.AmountUnit.HasValue ? Formatting.GetLocalizedUnitName(w.AmountUnit.Value) : "",
                            equivalentPages = w.EquivalentPages,
                            fromSurah = (int?)w.FromSurah,
                            fromSurahName = w.FromSurah.HasValue ? Formatting.GetArabicSurahName(w.FromSurah.Value) : null,
                            fromAyah = w.FromAyah,
                            toSurah = (int?)w.ToSurah,
                            toSurahName = w.ToSurah.HasValue ? Formatting.GetArabicSurahName(w.ToSurah.Value) : null,
                            toAyah = w.ToAyah,
                            fromJuz = w.FromJuz,
                            toJuz = w.ToJuz,
                            fromPage = w.FromPage,
                            status = (int)w.Status,
                            statusName = Formatting.GetLocalizedStatusName(w.Status),
                            isCompleted = w.IsCompleted,
                            isUpcoming = w.IsUpcoming,
                            assignedDate = w.AssignedDate,
                            note = w.Note
                        })
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                // Fallback gracefully
                System.Diagnostics.Debug.WriteLine("Error loading student wirds: " + ex.Message);
            }
        }

        // Matn assignments
        var matnAssignments = new List<MatnAssignmentDto>();
        var matnProgresses = new List<StudentMatnProgressDto>();
        if (studentId.HasValue)
        {
            try
            {
                matnAssignments = (await _matnAssignmentService.GetByStudentIdAsync(studentId.Value)).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading student matn: " + ex.Message);
            }

            try
            {
                matnProgresses = (await _studentMatnProgressService.GetByStudentAsync(studentId.Value)).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error loading student matn progress: " + ex.Message);
            }
        }

        return Json(new
        {
            success = true,
            studentId = studentId,
            studentName = studentName,
            track = summary,
            sessions = sessions.OrderByDescending(s => s.AssignedDate),
            evaluations = evaluations.OrderByDescending(e => e.Date),
            wirds = wirdsList,
            matnAssignments = matnAssignments.OrderByDescending(m => m.AssignedDate),
            matnProgresses = matnProgresses
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AddEvaluation([FromBody] SanadEvaluationDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message, eval) = await _evaluationService.AddEvaluationAsync(dto, teacherId, instituteId.Value);
        return Json(new { success, message, evaluationId = eval?.Id });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Grant([FromBody] GrantSanadDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var (success, message, sanad, cert) = await _studentSanadService.GrantSanadAsync(
            dto,
            teacherId,
            instituteId.Value,
            baseUrl);

        if (!success)
            return BadRequest(new { success = false, message });

        return Ok(new
        {
            success = true,
            message,
            sanadId = sanad?.Id,
            certificateId = cert?.CertificateId,
            certificateNumber = cert?.CertificateNumber
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> UpdateSessionStatus([FromBody] UpdateSanadSessionStatusDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _sessionService.UpdateSessionStatusAsync(dto.SessionId, dto.Status, dto.Result);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> UpdateSessionNote([FromBody] UpdateSanadSessionNoteDto dto)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _sessionService.UpdateSessionNoteAsync(dto.SessionId, dto.Note);
        return Json(new { success, message });
    }

    [HttpGet]
    public async Task<IActionResult> GetSession(Guid sessionId)
    {
        var session = await _sessionService.GetSessionByIdAsync(sessionId);
        if (session == null)
            return NotFound(new { success = false, message = "الجلسة غير موجودة" });

        return Json(new { success = true, session });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> DeleteSession(Guid sessionId)
    {
        var teacherId = GetTeacherId();
        var instituteId = await GetInstituteIdAsync(teacherId);
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _sessionService.DeleteSessionAsync(sessionId, teacherId, instituteId.Value);
        return Json(new { success, message });
    }
}
