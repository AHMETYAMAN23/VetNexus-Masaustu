using VetNexus.DataAccess.Seed;

namespace VetNexus.Tests;

public class LocalDbGuardTests
{
    private const string Folder = @"C:\Users\x\AppData\Local\Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB\";

    private static string Line(string pipe, string folder = Folder) =>
        $"\"C:\\Program Files\\Microsoft SQL Server\\150\\LocalDB\\Binn\\sqlservr.exe\" -c -SMSSQL15E.LOCALDB -s{pipe} -d\"{folder}master.mdf\" -e\"{folder}error.log\"";

    [Theory]
    [InlineData(@"Server=(localdb)\MSSQLLocalDB;Database=VetNexus;Trusted_Connection=True", "MSSQLLocalDB")]
    [InlineData(@"Data Source=(LocalDB)\Proje;Initial Catalog=X", "Proje")]
    [InlineData(@"Server=.\SQLEXPRESS;Database=VetNexus", null)]
    [InlineData(@"Server=sunucu;Database=VetNexus", null)]
    public void InstanceName_reads_only_localdb(string connection, string? expected) =>
        Assert.Equal(expected, LocalDbGuard.InstanceName(connection));

    [Fact]
    public void Running_instance_process_is_kept() =>
        Assert.False(LocalDbGuard.IsLeftover(Line("LOCALDB#EA183E3B"), "MSSQLLocalDB", "LOCALDB#EA183E3B"));

    [Fact]
    public void Second_process_of_the_same_instance_is_leftover() =>
        Assert.True(LocalDbGuard.IsLeftover(Line("LOCALDB#FD773E5F"), "MSSQLLocalDB", "LOCALDB#EA183E3B"));

    [Fact]
    public void Process_of_a_stopped_instance_is_leftover() =>
        Assert.True(LocalDbGuard.IsLeftover(Line("LOCALDB#FD773E5F"), "MSSQLLocalDB", null));

    [Fact]
    public void Other_instances_are_not_touched() =>
        Assert.False(LocalDbGuard.IsLeftover(Line("LOCALDB#FD773E5F", Folder.Replace("MSSQLLocalDB", "ProjectsV13")), "MSSQLLocalDB", null));
}
