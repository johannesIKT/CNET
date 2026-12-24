using System.Data;
using bacit_dotnet.MVC.Models.Composite;
using Dapper;
using MySqlConnector;
//using Microsoft.Extensions.Configuration;
//using MySql.Data.MySqlClient;
//using System.Collections.Generic;
//using System.Linq;


namespace bacit_dotnet.MVC.Repositories;

public class ServiceFormRepository : IServiceFormRepository
{
    private readonly IConfiguration _config;

    public ServiceFormRepository(IConfiguration config)
    {
        _config = config;
    }

    public IDbConnection Connection => new MySqlConnection(_config.GetConnectionString("DefaultConnection"));

    public ServiceFormViewModel GetOneRowById(int id)
    {
        using (var dbConnection = Connection)
        {
            dbConnection.Open();
            var query = "SELECT * FROM ServiceFormEntry WHERE ServiceFormId = @Id";
            return dbConnection.QuerySingleOrDefault<ServiceFormViewModel>(query, new { Id = id });
        }
    }


    public IEnumerable<ServiceFormViewModel> GetSomeOrderInfo()
    {
        using (var dbConnection = Connection)
        {
            dbConnection.Open();
            return dbConnection.Query<ServiceFormViewModel>(
                "SELECT ServiceFormId, Customer, DateReceived, OrderNumber FROM ServiceFormEntry");
        }
    }

    public ServiceFormViewModel GetRelevantData(int id)
    {
        using (var dbConnection = Connection)
        {
            dbConnection.Open();
            var query =
                "SELECT ServiceFormId, OrderNumber, Customer, Email, Phone, Address, DateReceived FROM" +
                " ServiceFormEntry WHERE ServiceFormId = @Id";
            return dbConnection.QuerySingleOrDefault<ServiceFormViewModel>(query, new { Id = id });
        }
    }

    public void Insert(ServiceFormViewModel serviceFormViewModel)
    {
        using (var dbConnection = Connection)
        {
            dbConnection.Open();
            dbConnection.Execute(
                "INSERT INTO ServiceFormEntry (ServiceFormId, Customer, DateReceived, Address, Email, OrderNumber, Phone, ProductType, Year, Service, Warranty, SerialNumber, Agreement, RepairDescription, UsedParts, WorkHours, CompletionDate,ReplacedPartsReturned, ShippingMethod, CustomerSignature, RepairerSignature)" +
                " VALUES (@ServiceFormId, @Customer, @DateReceived, @Address, @Email, @OrderNumber, @Phone, @ProductType, @Year, @Service, @Warranty, @SerialNumber, @Agreement, @RepairDescription, @UsedParts, @WorkHours, @CompletionDate, @ReplacedPartsReturned, @ShippingMethod, @CustomerSignature, @RepairerSignature)",
                serviceFormViewModel);
        }
    }

    public bool Delete(int id)
    {
        using (var dbConnection = Connection)
        {
            dbConnection.Open();
            // Both deletes succeed or neither does. Disposing without a commit rolls back.
            using (var transaction = dbConnection.BeginTransaction())
            {
                // The checklist references the service form, so it has to be deleted first
                dbConnection.Execute("DELETE FROM Checklist WHERE ServiceFormId = @Id", new { Id = id }, transaction);
                var deleted = dbConnection.Execute(
                    "DELETE FROM ServiceFormEntry WHERE ServiceFormId = @Id", new { Id = id }, transaction);
                transaction.Commit();
                return deleted > 0;
            }
        }
    }
}