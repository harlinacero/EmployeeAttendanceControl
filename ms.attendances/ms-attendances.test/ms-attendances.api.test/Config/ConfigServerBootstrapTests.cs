using Microsoft.Extensions.Configuration;

namespace ms_attendances.api.test.Config
{
    public class ConfigServerBootstrapTests
    {
        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "EmployeeAttendanceControl.sln")))
                directory = directory.Parent;
            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found above " + AppContext.BaseDirectory);
        }

        [Fact]
        public void AppSettingsShouldDeclareSpringApplicationName()
        {
            // Arrange
            var appsettings = Path.Combine(FindRepositoryRoot(), "ms.attendances", "ms.attendances.api", "appsettings.json");
            var config = new ConfigurationBuilder().AddJsonFile(appsettings, optional: false).Build();

            // Act + Assert
            Assert.Equal("ms-attendances", config["spring:application:name"]);
        }

        [Fact]
        public void AppSettingsShouldConfigureFailFastAsFalse()
        {
            // Arrange
            var appsettings = Path.Combine(FindRepositoryRoot(), "ms.attendances", "ms.attendances.api", "appsettings.json");
            var config = new ConfigurationBuilder().AddJsonFile(appsettings, optional: false).Build();

            // Act + Assert
            Assert.False(bool.Parse(config["spring:cloud:config:failFast"]!));
        }
    }
}
