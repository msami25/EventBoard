using EventBoard.Api.Controllers;
using EventBoard.Api.Data;
using EventBoard.Api.Services;

namespace EventBoard.Tests.UnitTests;

public class ArchitectureBoundaryTests
{
    [Fact]
    public void Controllers_DoNotDependOnAppDbContext()
    {
        var controllerTypes = typeof(AuthController).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(AuthController).Namespace &&
                           type.Name.EndsWith("Controller", StringComparison.Ordinal));

        foreach (var controllerType in controllerTypes)
        {
            Assert.DoesNotContain(
                controllerType.GetConstructors().SelectMany(constructor => constructor.GetParameters()),
                parameter => parameter.ParameterType == typeof(AppDbContext));
        }
    }

    [Theory]
    [InlineData(typeof(EventsController), typeof(IEventService))]
    [InlineData(typeof(AdminUsersController), typeof(IAdminUserService))]
    [InlineData(typeof(ReportsController), typeof(IReportService))]
    public void ReviewedControllers_DependOnTheirServiceBoundary(
        Type controllerType,
        Type serviceType)
    {
        Assert.Contains(
            controllerType.GetConstructors().SelectMany(constructor => constructor.GetParameters()),
            parameter => parameter.ParameterType == serviceType);
    }
}
