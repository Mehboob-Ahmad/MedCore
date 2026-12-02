using MedicHp.Domain.Entities.Clinical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicHp.Persistence.Configurations.Clinical;

public class ConsultationAddendumConfiguration : IEntityTypeConfiguration<ConsultationAddendum>
{
    public void Configure(EntityTypeBuilder<ConsultationAddendum> builder)
    {
        builder.ToTable("ConsultationAddendums", "Clinical".ToLower());
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("NOW()");

        builder.HasIndex(x => x.ConsultationId);

        builder.HasOne(x => x.Consultation)
            .WithMany(c => c.Addenda)
            .HasForeignKey(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AddedByDoctor)
            .WithMany()
            .HasForeignKey(x => x.AddedByDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
