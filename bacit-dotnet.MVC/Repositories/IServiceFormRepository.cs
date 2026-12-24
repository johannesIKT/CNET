using bacit_dotnet.MVC.Models.Composite;

namespace bacit_dotnet.MVC.Repositories;

public interface IServiceFormRepository
{
    public IEnumerable<ServiceFormViewModel> GetSomeOrderInfo();
    public ServiceFormViewModel GetRelevantData(int id);

    public ServiceFormViewModel GetOneRowById(int id);

    void Insert(ServiceFormViewModel serviceFormViewModel);

    // Deletes the service form and its checklist. Returns false if the service form doesn't exist.
    bool Delete(int id);
}