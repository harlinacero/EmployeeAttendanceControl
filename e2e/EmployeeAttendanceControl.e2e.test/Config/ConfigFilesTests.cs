using System.Text.RegularExpressions;

namespace EmployeeAttendanceControl.e2e.test.Config
{
    /// <summary>
    /// Stack-free: validates that ms.config/config-repo/ has the expected structure and contains no plain-text secrets.
    /// </summary>
    public class ConfigFilesTests
    {
        private static readonly string[] Environments = ["dev", "qs", "pre-production", "production"];
        private static readonly string[] ServiceFiles = ["ms-users.yml", "ms-employees.yml", "ms-attendances.yml", "ms-gateway.yml", "ms-assistant.yml"];

        private static readonly Regex SecretValuePattern = new(
            @"Password\s*=\s*\S+|password\s*:\s*\S+|ApiKey\s*:\s*[A-Za-z0-9/+]{10,}|sk-ant-",
            RegexOptions.IgnoreCase);

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "EmployeeAttendanceControl.sln")))
                directory = directory.Parent;
            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found above " + AppContext.BaseDirectory);
        }

        private static string ConfigRepo => Path.Combine(FindRepositoryRoot(), "ms.config", "config-repo");

        [Fact]
        public void ReadmeShouldContainTodoNote()
        {
            // Arrange
            var readmePath = Path.Combine(FindRepositoryRoot(), "ms.config", "README.md");

            // Act
            var exists = File.Exists(readmePath);
            var content = exists ? File.ReadAllText(readmePath) : string.Empty;

            // Assert
            Assert.True(exists, "ms.config/README.md does not exist");
            Assert.Contains("TODO", content, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ConfigRepoShouldHaveAllEnvironmentFolders()
        {
            // Arrange / Act / Assert
            foreach (var env in Environments)
                Assert.True(Directory.Exists(Path.Combine(ConfigRepo, env)), $"Missing environment folder: config-repo/{env}/");
        }

        [Fact]
        public void EachEnvironmentFolderShouldHaveAllServiceFiles()
        {
            // Arrange / Act / Assert
            foreach (var env in Environments)
                foreach (var file in ServiceFiles)
                    Assert.True(
                        File.Exists(Path.Combine(ConfigRepo, env, file)),
                        $"Missing config file: config-repo/{env}/{file}");
        }

        [Fact]
        public void ConfigRepoShouldContainNoPlainTextSecrets()
        {
            // Arrange
            var yamlFiles = Directory.Exists(ConfigRepo)
                ? Directory.EnumerateFiles(ConfigRepo, "*.yml", SearchOption.AllDirectories).ToList()
                : [];

            // Act
            var offending = yamlFiles
                .Where(path => SecretValuePattern.IsMatch(File.ReadAllText(path)))
                .Select(path => Path.GetRelativePath(FindRepositoryRoot(), path))
                .ToList();

            // Assert
            Assert.True(yamlFiles.Count >= 20, $"Expected at least 20 YAML config files, found {yamlFiles.Count}");
            Assert.True(offending.Count == 0, "YAML files with potential plain-text secrets: " + string.Join(", ", offending));
        }
    }
}
