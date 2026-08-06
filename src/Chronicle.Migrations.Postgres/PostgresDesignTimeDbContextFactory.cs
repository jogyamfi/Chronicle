using Chronicle.Web.Configuration;
using Chronicle.Web.Data;

namespace Chronicle.Migrations.Postgres;

public class PostgresDesignTimeDbContextFactory : DesignTimeDbContextFactoryBase
{
    protected override DatabaseProvider Provider => DatabaseProvider.Postgres;
}
