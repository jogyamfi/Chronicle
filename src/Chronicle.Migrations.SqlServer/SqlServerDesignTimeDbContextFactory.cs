using Chronicle.Web.Configuration;
using Chronicle.Web.Data;

namespace Chronicle.Migrations.SqlServer;

public class SqlServerDesignTimeDbContextFactory : DesignTimeDbContextFactoryBase
{
    protected override DatabaseProvider Provider => DatabaseProvider.SqlServer;
}
