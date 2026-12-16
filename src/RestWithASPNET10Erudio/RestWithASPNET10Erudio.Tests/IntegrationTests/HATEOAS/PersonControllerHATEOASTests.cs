using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using RestWithASPNET10Erudio.Data.DTO.V1;
using RestWithASPNET10Erudio.Tests.IntegrationTests.Tools;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RestWithASPNET10Erudio.Tests.IntegrationTests.HATEOAS
{
    [TestCaseOrderer(
        TestConfigs.TestCaseOrdererFullName,
        TestConfigs.TestCaseOrdererAssembly)]
    public class PersonControllerHATEOASTests
        : IClassFixture<SqlServerFixture>
    {
        private readonly HttpClient _httpClient;
        private static PersonDTO? _person;
        private static TokenDTO? _token;

        public PersonControllerHATEOASTests(SqlServerFixture sqlFixture)
        {
            var factory = new CustomWebApplicationFactory<Program>();

            _httpClient = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("http://localhost")
                }
            );
        }

        private void AssertLinkPattern(string content, string rel)
        {
            var pattern =
                $@"""rel"":\s*""{rel}"".*?""href"":\s*""https?://.+/api/person/v1.*?""";
            Regex.IsMatch(content, pattern).Should()
                .BeTrue($"Link with rel='{rel}' should exist and have valid href");
        }

        [Fact(DisplayName = "00 - Sign In")]
        [TestPriority(0)]
        public async Task SignIn_ShouldReturnToken()
        {
            // Arrange
            var credentials = new UserDTO
            {
                Username = "leandro",
                Password = "admin123"
            };

            // Act
            var response = await _httpClient
                .PostAsJsonAsync("api/auth/signin", credentials);

            // Assert
            response.EnsureSuccessStatusCode();

            var token = await response.Content
                .ReadFromJsonAsync<TokenDTO>();

            token.Should().NotBeNull();

            token.AccessToken.Should().NotBeNullOrWhiteSpace();
            token.RefreshToken.Should().NotBeNullOrWhiteSpace();

            _token = token;
        }

        [Fact(DisplayName = "01 - Create Person")]
        [TestPriority(1)]
        public async Task CreatePerson_ShouldContainHateoasLinks()
        {
            // Arrange
            _httpClient.DefaultRequestHeaders.Authorization
                = new AuthenticationHeaderValue
                    ("Bearer", _token?.AccessToken);

            var request = new PersonDTO
            {
                FirstName = "David",
                LastName = "Heinemeier",
                Address = "Copenhagen - Denmark",
                Gender = "Male",
                Enabled = true
            };

            var response = await _httpClient.PostAsJsonAsync(
                "/api/person/v1", request);

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            _person = await response.Content.ReadFromJsonAsync<PersonDTO>();

            AssertLinkPattern(content, "collection");
            AssertLinkPattern(content, "self");
            AssertLinkPattern(content, "create");
            AssertLinkPattern(content, "update");
            AssertLinkPattern(content, "delete");
        }

        [Fact(DisplayName = "02 - Update Person")]
        [TestPriority(2)]
        public async Task UpdatePerson_ShouldContainHateoasLinks()
        {
            // Arrange
            _httpClient.DefaultRequestHeaders.Authorization
                = new AuthenticationHeaderValue
                    ("Bearer", _token?.AccessToken);

            _person!.LastName = "Heinemeier Hansson";

            // Act
            var response = await _httpClient.PutAsJsonAsync(
                "/api/person/v1", _person);

            // Assert
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();

            _person = await response.Content.ReadFromJsonAsync<PersonDTO>();

            AssertLinkPattern(content, "collection");
            AssertLinkPattern(content, "self");
            AssertLinkPattern(content, "create");
            AssertLinkPattern(content, "update");
            AssertLinkPattern(content, "delete");
        }

        [Fact(DisplayName = "03 - Disable Person By Id")]
        [TestPriority(3)]
        public async Task DisablePersonById_ShouldContainHateoasLinks()
        {
            // Arrange
            _httpClient.DefaultRequestHeaders.Authorization
                = new AuthenticationHeaderValue
                    ("Bearer", _token?.AccessToken);

            // Act
            var response = await _httpClient.PatchAsync(
                $"/api/person/v1/{_person!.Id}", null);

            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();

            _person = await response.Content.ReadFromJsonAsync<PersonDTO>();

            AssertLinkPattern(content, "collection");
            AssertLinkPattern(content, "self");
            AssertLinkPattern(content, "create");
            AssertLinkPattern(content, "update");
            AssertLinkPattern(content, "delete");

        }

        [Fact(DisplayName = "04 - Get Person By Id")]
        [TestPriority(4)]
        public async Task GetPersonById_ShouldContainHateoasLinks()
        {
            // Arrange
            _httpClient.DefaultRequestHeaders.Authorization
                = new AuthenticationHeaderValue
                    ("Bearer", _token?.AccessToken);

            // Act
            var response = await _httpClient.GetAsync(
                $"/api/person/v1/{_person!.Id}");

            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();

            _person = await response.Content.ReadFromJsonAsync<PersonDTO>();

            AssertLinkPattern(content, "collection");
            AssertLinkPattern(content, "self");
            AssertLinkPattern(content, "create");
            AssertLinkPattern(content, "update");
            AssertLinkPattern(content, "delete");
        }

        [Fact(DisplayName = "05 - Find Paged Persons with HATEOAS")]
        [TestPriority(5)]
        public async Task FindAll_ShouldReturnLinksForEachPerson()
        {
            // Arrange
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _token?.AccessToken);

            const string endpoint = "api/person/v1/asc/10/1";

            var expectedRels = new[]
            {
                "collection",
                "self",
                "create",
                "update",
                "patch",
                "delete"
            };

            // Act
            using var response = await _httpClient.GetAsync(endpoint);

            var content = await response.Content.ReadAsStringAsync();

            // Assert: Validate HTTP response
            response.IsSuccessStatusCode.Should().BeTrue(
                $"the endpoint should return a successful response. " +
                $"Status: {(int)response.StatusCode}. Body: {content}");

            // Assert: Validate JSON response
            content.Should().NotBeNullOrWhiteSpace();

            using var document = JsonDocument.Parse(content);

            var root = document.RootElement;

            root.ValueKind.Should().Be(JsonValueKind.Object);

            // Validate

        }
    }
}