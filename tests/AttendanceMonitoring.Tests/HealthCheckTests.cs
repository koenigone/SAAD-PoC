using System.Net;

namespace AttendanceMonitoring.Tests;

[Collection(DatabaseCollection.Name)]
public class HealthCheckTests(PocApiFactory factory) : IClassFixture<PocApiFactory>
{
    [Fact]
    public async Task Health_endpoint_returns_healthy_without_sign_in()
    {
        var response = await factory.ClientFor(null).GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
