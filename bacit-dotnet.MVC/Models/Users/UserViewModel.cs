using bacit_dotnet.MVC.Entities;
using bacit_dotnet.MVC.Repositories;

namespace bacit_dotnet.MVC.Models.Users
{
    public class UserViewModel
    {
        public string Name { get; set; }
      
        public string Email { get; set; }

        public List<UserEntity> Users { get; set; }
        
        public bool IsAdmin { get; set; }

        // E-mails of the users in the list that are administrators
        public HashSet<string> AdminEmails { get; set; } = new();
    }
}