using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using bacit_dotnet.MVC.Repositories;

namespace bacit_dotnet.MVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServiceOrderController : Controller
    {
        private readonly IServiceFormRepository _repository;

        public ServiceOrderController(IServiceFormRepository repository)
        {
            _repository = repository;
        }

        public IActionResult Index()
        {
            var serviceFormEntry = _repository.GetSomeOrderInfo();
            return View(serviceFormEntry);
        }

        // Deletes the order: the service form and its checklist, if it has one
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (_repository.Delete(id))
            {
                TempData["Success"] = "Serviceordren er slettet.";
            }
            else
            {
                TempData["Error"] = "Fant ikke serviceordren. Den kan allerede være slettet.";
            }

            return RedirectToAction("Index");
        }
    }
}