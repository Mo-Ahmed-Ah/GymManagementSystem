using GymManagementSystem.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymManagementSystem.DAL.Data.Configurations;

public class TrainerConfigurations : GymUserConfigurations<Trainer>
{
    public new void Configure(EntityTypeBuilder<Trainer> builder)
    {
        builder.Property(t => t.CreatedAt)
               .HasColumnName("HiringDate")
               .HasDefaultValueSql("GETDATE()");

        builder.HasOne(t => t.ApplicationUser)
               .WithOne(user => user.Trainer)
               .HasForeignKey<Trainer>(t => t.ApplicationUserId)
               .OnDelete(DeleteBehavior.NoAction);

        base.Configure(builder);
    }
}
