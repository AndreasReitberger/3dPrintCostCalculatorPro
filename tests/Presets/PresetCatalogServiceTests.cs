using NUnit.Framework;
using PrintCostCalculator3d.Models.Presets;
using System.Net;

namespace PrintCostCalculator3d.Tests
{
    public class PresetCatalogServiceTests
    {
        sealed class FakeDatabase : HttpMessageHandler
        {
            public int Version { get; set; }
            public bool IsOffline { get; set; }
            public string? Body { get; set; }
            public List<string> Requests { get; } = [];

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string path = request.RequestUri!.AbsolutePath;
                Requests.Add(path);
                if (IsOffline) throw new HttpRequestException("offline");
                string body = path == "/presets/v1/meta.json" ? $"{{\"version\": {Version}}}" : Body ?? Catalog(Version);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
            }
        }

        static string Catalog(int version) => $"{{\"meta\": {{\"version\": {version}}}}}";

        FakeDatabase _database = null!;
        string _directory = null!;
        string CacheFilePath => Path.Combine(_directory, "presets", "catalog_v1.json");

        PresetCatalogService Create(int? bundledVersion) => new(
            new HttpClient(_database, disposeHandler: false) { BaseAddress = new Uri("https://example.com/") },
            CacheFilePath,
            () => Task.FromResult(bundledVersion is int version ? Catalog(version) : null));

        [SetUp]
        public void SetUp()
        {
            _database = new();
            _directory = Directory.CreateTempSubdirectory("presets").FullName;
        }

        [TearDown]
        public void TearDown()
        {
            _database.Dispose();
            Directory.Delete(_directory, recursive: true);
        }

        [Test]
        public async Task DownloadsOnlyNewerCatalogAndCachesIt()
        {
            _database.Version = 3;
            Assert.That((await Create(bundledVersion: 2).RefreshAsync()).Version, Is.EqualTo(3));
            Assert.That(_database.Requests, Is.EqualTo(new[] { "/presets/v1/meta.json", "/presets/v1.json" }));

            // Next start: the download is used offline and is not repeated
            _database.Requests.Clear();
            PresetCatalogService service = Create(bundledVersion: 2);
            Assert.That((await service.LoadLocalAsync()).Version, Is.EqualTo(3));
            Assert.That(_database.Requests, Is.Empty);
            await service.RefreshAsync();
            Assert.That(_database.Requests, Is.EqualTo(new[] { "/presets/v1/meta.json" }));
        }

        [Test]
        public async Task ChecksOnceUnlessForced()
        {
            _database.Version = 2;
            PresetCatalogService service = Create(bundledVersion: 2);
            await service.RefreshAsync();
            await service.RefreshAsync();
            Assert.That(_database.Requests, Has.Count.EqualTo(1));
            await service.RefreshAsync(force: true);
            Assert.That(_database.Requests, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task KeepsLocalCatalogOfflineAndChecksAgain()
        {
            _database.Version = 3;
            _database.IsOffline = true;
            PresetCatalogService service = Create(bundledVersion: 2);
            await Assert.ThrowsAsync<HttpRequestException>(() => service.RefreshAsync());
            Assert.That(service.Current.Version, Is.EqualTo(2));

            _database.IsOffline = false;
            Assert.That((await service.RefreshAsync()).Version, Is.EqualTo(3));
        }

        [Test]
        public async Task KeepsLocalCatalogIfDownloadIsBroken()
        {
            _database.Version = 3;
            _database.Body = "null";
            Assert.That((await Create(bundledVersion: 2).RefreshAsync()).Version, Is.EqualTo(2));
            Assert.That(File.Exists(CacheFilePath), Is.False);
        }

        [Test]
        public async Task UsesNewerOneOfCacheAndSnapshot()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CacheFilePath)!);
            File.WriteAllText(CacheFilePath, Catalog(4));
            Assert.That((await Create(bundledVersion: 5).LoadLocalAsync()).Version, Is.EqualTo(5));
            Assert.That((await Create(bundledVersion: 2).LoadLocalAsync()).Version, Is.EqualTo(4));

            File.WriteAllText(CacheFilePath, "broken");
            Assert.That((await Create(bundledVersion: 2).LoadLocalAsync()).Version, Is.EqualTo(2));
            Assert.That(await Create(bundledVersion: null).LoadLocalAsync(), Is.SameAs(PresetCatalog.Empty));
        }
    }
}
