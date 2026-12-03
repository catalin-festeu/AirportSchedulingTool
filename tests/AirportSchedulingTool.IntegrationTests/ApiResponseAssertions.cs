using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.IntegrationTests
{
    internal static class ApiResponseAssertions
    {
        public static async Task AssertConflictAsync(HttpResponseMessage response, Error expected)
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(expected.Code, problem.GetProperty("code").GetString());
        }
    }
}
