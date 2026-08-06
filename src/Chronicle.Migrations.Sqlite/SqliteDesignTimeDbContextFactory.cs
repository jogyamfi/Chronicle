using Chronicle.Web.Configuration;
using Chronicle.Web.Data;

namespace Chronicle.Migrations.Sqlite;

public class SqliteDesignTimeDbContextFactory : DesignTimeDbContextFactoryBase
{
    protected override DatabaseProvider Provider => DatabaseProvider.Sqlite;
}
