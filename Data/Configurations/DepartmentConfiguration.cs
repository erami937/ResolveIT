using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HelpDesk.Data.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(department => department.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(department => department.Name)
            .IsUnique();

        builder.HasData(
            new Department { Id = 1, Name = "Informatique" },
            new Department { Id = 2, Name = "Ressources humaines" },
            new Department { Id = 3, Name = "Finance" },
            new Department { Id = 4, Name = "Marketing" },
            new Department { Id = 5, Name = "Administration" });
    }
}
