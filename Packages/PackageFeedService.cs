//==============================================================================  
/// MIT License  
///  
/// Copyright (c) 2023 Rockwell Automation, Inc.  
///  
/// Permission is hereby granted, free of charge, to any person obtaining a copy  
/// of this software and associated documentation files (the "Software"), to deal  
/// in the Software without restriction, including without limitation the rights  
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell  
/// copies of the Software, and to permit persons to whom the Software is  
/// furnished to do so, subject to the following conditions:  
///  
/// The above copyright notice and this permission notice shall be included in all  
/// copies or substantial portions of the Software.  
///  
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR  
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,  
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE  
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER  
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,  
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE  
/// SOFTWARE.  
///  
//==============================================================================

using System.IO.Compression;
using System.Text.Json;

namespace PackageFeedServer.Packages {
    internal class PackageFeedService : IPackageFeedService {
        private readonly List<Package> allPackages = [];
        private string? packageFeedDirectory;
        private readonly JsonSerializerOptions jsonOptions;

        private ILogger Logger { get; }

        private string GetDirectory(Package package)               => Path.Combine(PackageFeedDirectory, package.Name);
        private string GetDirectory(PackageVersion packageVersion) => Path.Combine(PackageFeedDirectory, packageVersion.Name, packageVersion.Version.ToString());

        public string PackageFeedDirectory {
            get {
                if (packageFeedDirectory == null) {
                    packageFeedDirectory = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "PackageFeedServer",
                        "Packages");
                    if (!Directory.Exists(packageFeedDirectory)) {
                        Directory.CreateDirectory(packageFeedDirectory);
                    }
                }
                return packageFeedDirectory;
            }
        }

        public PackageFeedService(ILogger<PackageFeedService> logger) {
            Logger = logger;

            jsonOptions = new JsonSerializerOptions {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                PropertyNameCaseInsensitive = true,
            };

            InitializePackagesFromDisk();
        }

        internal void InitializePackagesFromDisk() {
            Logger.LogInformation("Searching for packages from {PackageFeedDirectory}", PackageFeedDirectory);
            var count = 0;
            foreach (var dir in Directory.GetDirectories(PackageFeedDirectory)) {
                var packageName = System.IO.Path.GetFileName(dir);
                var package = FindCreatePackage(packageName);
                Logger.LogInformation("Found package {Package}", package);
                foreach (var versionDir in Directory.GetDirectories(dir)) {
                    var versionName = Path.GetFileName(versionDir);
                    var e3dSpecName = $"{packageName}.{versionName}.e3dspec";
                    var e3dSpecPath = Path.Combine(versionDir, e3dSpecName);
                    var json = File.ReadAllText(e3dSpecPath);
                    var packageVersion = JsonSerializer.Deserialize<PackageVersion>(json, jsonOptions);
                    if (packageVersion == null) {
                        Logger.LogError("Failed to deserialize {E3DSpecPath} correctly", e3dSpecPath);
                        continue;
                    }
                    Logger.LogInformation("Found version {Version}", Path.GetFileNameWithoutExtension(e3dSpecPath));
                    package.Versions.Add(packageVersion);
                    count++;
                }
            }
            Logger.LogInformation("Found {PackageCount} packages and {VersionCount} versions.", allPackages.Count, count);
        }

        public Package FindCreatePackage(string name) {
            var package = FindPackage(name);
            package ??= CreatePackage(name);
            return package;
        }

        public Package? FindPackage(string name) {
            return allPackages.FirstOrDefault(p => name.Equals(p.Name, StringComparison.CurrentCultureIgnoreCase));
        }

        private Package CreatePackage(string name) {
            Directory.CreateDirectory(Path.Combine(PackageFeedDirectory, name));
            var package = new Package { Name = name };
            allPackages.Add(package);
            return package;
        }

        private async Task<PackageVersion> CreateVersion(Package package, PackageUpload packageUpload) {
            ArgumentNullException.ThrowIfNull(packageUpload.Version);
            ArgumentNullException.ThrowIfNull(packageUpload.Content);

            var dir = Path.Combine(GetDirectory(package), packageUpload.Version.ToString());
            Directory.CreateDirectory(dir);

            var stream = new MemoryStream(packageUpload.Content);
            ZipFile.ExtractToDirectory(stream, dir);

            var specName = $"{package.Name}.{packageUpload.Version}.e3dspec";

            using var fs = new FileStream(Path.Combine(dir, specName), FileMode.Open);
            PackageVersion packageVersion = (await JsonSerializer.DeserializeAsync<PackageVersion>(fs)) ?? throw new InvalidOperationException("Failed to deserialize package spec file.");
            await File.WriteAllBytesAsync(Path.Combine(dir, "content.pkg"), packageUpload.Content);
            package.Versions.Add(packageVersion);
            return packageVersion;
        }

        public IEnumerable<PackageVersion> GetAllVersions() {
            return allPackages
                .SelectMany(p => p.Versions)
                .OrderBy(p => p.Name)
                .ThenByDescending(p => p.Version);
        }

        public async Task UploadPackageAsync(PackageUpload packageUpload) {
            if (packageUpload.Name == null) {
                throw new InvalidOperationException("Package name is required.");
            }
            if (packageUpload.Version == null) {
                throw new InvalidOperationException("Package version is required.");
            }
            Package package = FindCreatePackage(packageUpload.Name);
            if (package.Versions.Any(pv => pv.Version == packageUpload.Version)) {
                throw new InvalidOperationException("Package version already exists.");
            }
            await CreateVersion(package, packageUpload);
        }

        public async Task<byte[]?> GetResourceBytesAsync(string name, Version version, string resourcePath) {
            var result = FindPackage(name)?.Versions
                .FirstOrDefault(pv => pv.Version == version);
            if (result == null) {
                return null;
            }
            var dir = GetDirectory(result);
            var contentPath = Path.Combine(dir, resourcePath);
            if (!File.Exists(contentPath)) {
                return null;
            }

            return await File.ReadAllBytesAsync(contentPath);
        }

        public string? GetResourceUri(string name, Version version, string? resourcePath) {
            var result = FindPackage(name)?.Versions
                .FirstOrDefault(pv => pv.Version == version);
            if (result == null) {
                return null;
            }

            if (resourcePath == null) {
                return Path.Combine("documentation", result.Name, result.Version.ToString(), "doc", "index.md");
            }

            return Path.Combine(result.Name, result.Version.ToString(), resourcePath);
        }
    }
}
