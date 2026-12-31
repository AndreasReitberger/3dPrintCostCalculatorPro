using NUnit.Framework;
using PrintCostCalculator3d.Models.RemoteConfig;
using System.Net;
using System.Text.Json;

namespace PrintCostCalculator3d.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class RemoteConfigServiceTests
    {
        sealed record Config(int Value);

        Database _database = new();
        string _folder = string.Empty;

        [SetUp]
        public void SetUp()
        {
            _database = new();
            _folder = Directory.CreateTempSubdirectory("config").FullName;
        }

        [TearDown]
        public void TearDown()
        {
            _database.Dispose();
            Directory.Delete(_folder, recursive: true);
        }

        [Test]
        public async Task Download_IsUsedOfflineAfterARestart()
        {
            Assert.That(await Create().LoadLocalAsync(), Is.Null);
            Assert.That((await Create().RefreshAsync())?.Value, Is.EqualTo(1));
            Assert.That(_database.Urls, Is.EqualTo(new[] { "https://db.test/Configuration.json" }));

            _database.Json = null;
            RemoteConfigService<Config> service = Create();
            await Assert.ThrowsAsync<HttpRequestException>(() => service.RefreshAsync());
            Assert.That((await service.LoadLocalAsync())?.Value, Is.EqualTo(1));
        }

        [Test]
        public async Task Refresh_ReturnsANewInstanceOnlyAfterAChange()
        {
            await Create().RefreshAsync();
            RemoteConfigService<Config> service = Create();
            Config? local = await service.LoadLocalAsync();
            Assert.That(await service.RefreshAsync(), Is.SameAs(local));
            _database.Json = "{\"Value\":2}";
            Assert.That((await service.RefreshAsync())?.Value, Is.EqualTo(2));
        }

        [Test]
        public async Task MissingNode_KeepsTheLastConfiguration()
        {
            RemoteConfigService<Config> service = Create();
            await service.RefreshAsync();
            _database.Json = "null";
            Assert.That((await service.RefreshAsync())?.Value, Is.EqualTo(1));
            Assert.That((await Create().LoadLocalAsync())?.Value, Is.EqualTo(1));
        }

        [Test]
        public async Task BrokenCache_IsIgnored()
        {
            await File.WriteAllTextAsync(CacheFile, "{\"Val");
            RemoteConfigService<Config> service = Create();
            Assert.That(await service.LoadLocalAsync(), Is.Null);
            Assert.That((await service.RefreshAsync())?.Value, Is.EqualTo(1));
        }

        string CacheFile => Path.Combine(_folder, "config.json");

        RemoteConfigService<Config> Create() => new(new HttpClient(_database, disposeHandler: false) { BaseAddress = new Uri("https://db.test/") },
            CacheFile, json => JsonSerializer.Deserialize<Config>(json));

        sealed class Database : HttpMessageHandler
        {
            /// <summary><c>null</c> is offline</summary>
            public string? Json { get; set; } = "{\"Value\":1}";
            public List<string> Urls { get; } = [];

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Urls.Add(request.RequestUri!.ToString());
                if (Json is null) throw new HttpRequestException("Offline");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Json) });
            }
        }
    }
}
