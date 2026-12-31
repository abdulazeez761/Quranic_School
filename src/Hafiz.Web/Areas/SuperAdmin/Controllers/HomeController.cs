using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    [Authorize(Roles = "SuperAdmin")]
    public class HomeController : Controller
    {
        private readonly IInstituteService _instituteService;
        private readonly IContactMessageService _contactMessageService;

        public HomeController(
            IInstituteService instituteService,
            IContactMessageService contactMessageService
        )
        {
            _instituteService = instituteService;
            _contactMessageService = contactMessageService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var institutes = await _instituteService.GetAllAsync();
            var (_, archivedCount) = await _instituteService.GetCountsAsync();
            var messageCounts = await _contactMessageService.GetStatusCountsAsync();
            var recentMessages = await _contactMessageService.GetRecentAsync(5);

            ViewBag.ArchivedInstitutesCount = archivedCount;
            ViewBag.UnreadMessagesCount = messageCounts[Domain.Enums.ContactMessageStatus.New];
            ViewBag.TotalMessagesCount = messageCounts.Values.Sum();
            ViewBag.RecentMessages = recentMessages;

            return View(institutes);
        }
    }
}
