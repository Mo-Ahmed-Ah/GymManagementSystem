using GymManagementSystem.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymManagementSystem.DAL.Data.Configurations;

public class MemberConfigurations : GymUserConfigurations<Member>
{
    public new void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.Property(m => m.CreatedAt)
               .HasColumnName("JoinDate")
               .HasDefaultValueSql("GETDATE()");

        builder.HasOne(m => m.ApplicationUser)
               .WithOne(user => user.Member)
               .HasForeignKey<Member>(m => m.ApplicationUserId)
               .OnDelete(DeleteBehavior.NoAction);

        base.Configure(builder);
    }
}
