using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;
using FinanceProcessor.Infrastructure.Data.Contexts;

namespace FinanceProcessor.Infrastructure.Data.DesignTime;

public class FinanceProcessorContextFactory : IDesignTimeDbContextFactory<FinanceProcessorContext>
{
    public FinanceProcessorContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FinanceProcessorContext>();
        optionsBuilder.UseSqlServer("Server=localhost;Database=FinanceProcessor;Integrated Security=SSPI;TrustServerCertificate=true;");

        return new FinanceProcessorContext(optionsBuilder.Options);
    }
}