using Microsoft.EntityFrameworkCore;

namespace VetNexus.DataAccess;

public class VetNexusDbContext(DbContextOptions<VetNexusDbContext> options) : DbContext(options)
{
}
