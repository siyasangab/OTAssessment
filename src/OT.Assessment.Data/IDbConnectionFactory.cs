using System.Data;

namespace OT.Assessment.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}