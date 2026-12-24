/*
 *Author Johannes aka Lord Of CheckLists
 * Patch 2.1 patch makes it possible to view created checklists in realtime
 * Irepository is updated from void to int
 */

using bacit_dotnet.MVC.Models.Composite;
using Microsoft.AspNetCore.Mvc;
using bacit_dotnet.MVC.Repositories;

namespace bacit_dotnet.MVC.Controllers
{
    /*
     *The controller's constructor accepts an ICheckListRepository instance.
     *The _repository private readonly field stores the repository instance.*/
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    public class CheckListController : Controller
    {
        private readonly ICheckListRepository _repository;
        private readonly IServiceFormRepository _serviceFormRepository;

        public CheckListController(ICheckListRepository repository, IServiceFormRepository serviceFormRepository)
        {
            _repository = repository;
            _serviceFormRepository = serviceFormRepository;
        }
       /*
        * public IActionResult Index() is a method that handles HTTP GET requests
        * It returns an empty checklist for the given service form,
        * or the filled out checklist if the service form already has one
        */
        public IActionResult Index(int serviceFormId)
        {
            return RedirectIfNotFillable(serviceFormId)
                   ?? View(new CheckListViewModel { ServiceFormId = serviceFormId });
        }     
        /*
         * [HttpPost]from the Index method deals with POST requests
         * -from CheckList viewpage that uses the POST Method to submit the form data
         */
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(CheckListViewModel checkListViewModel)
        {
            var redirect = RedirectIfNotFillable(checkListViewModel.ServiceFormId);
            if (redirect != null)
            {
                return redirect;
            }

            if (ModelState.IsValid)
            {
                // Insert the repository in the controller
                // Redirects to FilledOutCheckListController
                var id = _repository.Insert(checkListViewModel);
                return RedirectToAction("Index", "FilledOutCheckList", new { id = id }); 
            }
            
            return View(checkListViewModel);
        }

        // A checklist needs an existing service form, and a service form can only have one checklist
        private IActionResult? RedirectIfNotFillable(int serviceFormId)
        {
            if (_serviceFormRepository.GetRelevantData(serviceFormId) == null)
            {
                return RedirectToAction("Index", "ServiceOrder");
            }

            var existing = _repository.GetRelevantData(serviceFormId);
            return existing == null
                ? null
                : RedirectToAction("Index", "FilledOutCheckList", new { id = existing.ChecklistId });
        }
    }
}