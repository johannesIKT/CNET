using bacit_dotnet.MVC.Entities;
using bacit_dotnet.MVC.Models.Users;
using bacit_dotnet.MVC.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace bacit_dotnet.MVC.Controllers
{
    /// <summary>
    ///  The User contoller is resposible for handling, editing user information.
    /// </summary>
    
    //Takes the interface IUserRepitory when making userRepository.
    // Allows only Admin user.
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly IUserRepository userRepository;

        public UsersController(IUserRepository userRepository)
        {
            this.userRepository = userRepository;
        }
        
        [HttpGet]
        public IActionResult Index(string? email)
        {
            var model = new UserViewModel();
            model.Users = userRepository.GetUsers();
            model.AdminEmails = model.Users.Select(x => x.Email).Where(userRepository.IsAdmin).ToHashSet();
            if (email != null)
            {
                var currentUser = model.Users.FirstOrDefault(x => x.Email == email);
                if (currentUser != null)
                {

                    model.Name = currentUser.Name;
                    model.Email = currentUser.Email;
                    model.IsAdmin = userRepository.IsAdmin(currentUser.Email);
                }
            }
            return View(model);
        }
        
        
        // [HttpPost] Takes the user input data, and saves the information.
        // Checks if user isAdmin, and updates the database accordingly.
        [HttpPost]
        public IActionResult Save(UserViewModel model)
        {

            UserEntity newUser = new UserEntity
            {
                Name = model.Name,
                Email = model.Email,
            };
            var roles = new List<string>();
            // Admins can't remove their own role, so there is always at least one left
            if (model.IsAdmin || IsCurrentUser(model.Email))
                roles.Add("Admin");

            if (userRepository.GetUsers().FirstOrDefault(x => x.Email.Equals(newUser.Email, StringComparison.InvariantCultureIgnoreCase)) != null)
                userRepository.Update(newUser, roles);
            else
                userRepository.Add(newUser);

            return RedirectToAction("Index");
        }

        // [HttpPost] promotes a user to administrator, or removes the role again.
        [HttpPost]
        public IActionResult SetAdmin(string email, bool isAdmin)
        {
            var user = userRepository.GetUsers().FirstOrDefault(x => x.Email == email);
            if (user == null)
                return NotFound();

            if (!isAdmin && IsCurrentUser(email))
            {
                TempData["Error"] = "Du kan ikke fjerne din egen administratorrolle.";
                return RedirectToAction("Index");
            }

            var roles = new List<string>();
            if (isAdmin)
                roles.Add("Admin");
            userRepository.Update(user, roles);

            if (userRepository.IsAdmin(email) != isAdmin)
                TempData["Error"] = $"Kunne ikke endre rollen til {email}. Brukeren må registrere seg først.";

            return RedirectToAction("Index");
        }

        private bool IsCurrentUser(string email)
        {
            return string.Equals(User?.Identity?.Name, email, StringComparison.OrdinalIgnoreCase);
        }

        // [HttpPost] takes the input data, and deletes the user.
        [HttpPost]
        public IActionResult Delete(string email)
        {
            userRepository.Delete(email);
            return RedirectToAction("Index");
        }
    }
}