using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class AppointmentConfiguration() : EntityConfiguration<Appointment>("Appointments")
{
    protected override void Map(EntityTypeBuilder<Appointment> b)
    {
        b.Property(e => e.Complaint).HasMaxLength(500);
        b.Property(e => e.CancelReason).HasMaxLength(300);
        b.HasIndex(e => new { e.VeterinarianId, e.StartsAt });
    }
}

public class ExaminationConfiguration() : EntityConfiguration<Examination>("Examinations")
{
    protected override void Map(EntityTypeBuilder<Examination> b)
    {
        b.Property(e => e.Complaint).HasMaxLength(500);
        b.Property(e => e.Findings).HasMaxLength(4000);
        b.Property(e => e.Notes).HasMaxLength(4000);
        b.Property(e => e.Diagnosis).HasMaxLength(500);
        b.Property(e => e.Temperature).HasPrecision(4, 1);
        b.HasIndex(e => new { e.AnimalId, e.Date });
        b.HasMany(e => e.Prescriptions).WithOne(e => e.Examination).HasForeignKey(e => e.ExaminationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ExaminationPrescriptionConfiguration() : EntityConfiguration<ExaminationPrescription>("ExaminationPrescriptions")
{
    protected override void Map(EntityTypeBuilder<ExaminationPrescription> b)
    {
        b.Property(e => e.Dose).HasMaxLength(100);
        b.Property(e => e.Route).HasMaxLength(50);
    }
}

public class TreatmentConfiguration() : EntityConfiguration<Treatment>("Treatments")
{
    protected override void Map(EntityTypeBuilder<Treatment> b)
    {
        b.Property(e => e.Dose).HasPrecision(18, 4);
        b.Property(e => e.Note).HasMaxLength(500);
        b.Ignore(e => e.LastDay);
        b.Ignore(e => e.TotalAmount);
        b.HasIndex(e => new { e.AnimalId, e.StartsOn });
        b.HasIndex(e => e.MeatWithdrawalEnd);
    }
}

public class CriticalAntibioticConfiguration() : EntityConfiguration<CriticalAntibiotic>("CriticalAntibiotics")
{
    protected override void Map(EntityTypeBuilder<CriticalAntibiotic> b)
    {
        b.Property(e => e.Name).HasMaxLength(60);
        b.HasIndex(e => e.Name).IsUnique();
    }
}

public class FeastOfSacrificeDateConfiguration() : EntityConfiguration<FeastOfSacrificeDate>("FeastOfSacrificeDates")
{
    protected override void Map(EntityTypeBuilder<FeastOfSacrificeDate> b) => b.HasIndex(e => e.Year).IsUnique();
}

public class SurgeryConfiguration() : EntityConfiguration<Surgery>("Surgeries")
{
    protected override void Map(EntityTypeBuilder<Surgery> b)
    {
        b.Property(e => e.AnaesthesiaMethod).HasMaxLength(100);
        b.Property(e => e.Complications).HasMaxLength(1000);
        b.Property(e => e.DischargeNote).HasMaxLength(2000);
        b.Property(e => e.EmergencyReason).HasMaxLength(500);
        b.HasIndex(e => e.Date);
    }
}

public class HospitalizationConfiguration() : EntityConfiguration<Hospitalization>("Hospitalizations")
{
    protected override void Map(EntityTypeBuilder<Hospitalization> b)
    {
        b.Property(e => e.CageNo).HasMaxLength(20);
        b.HasIndex(e => new { e.AnimalId, e.DischargedAt });
        b.HasMany(e => e.Notes).WithOne(e => e.Hospitalization).HasForeignKey(e => e.HospitalizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class HospitalizationNoteConfiguration() : EntityConfiguration<HospitalizationNote>("HospitalizationNotes")
{
    protected override void Map(EntityTypeBuilder<HospitalizationNote> b)
    {
        b.Property(e => e.Note).HasMaxLength(2000);
        b.Property(e => e.GivenMedicines).HasMaxLength(500);
        b.Property(e => e.Temperature).HasPrecision(4, 1);
    }
}

public class ConsentTemplateConfiguration() : EntityConfiguration<ConsentTemplate>("ConsentTemplates")
{
    protected override void Map(EntityTypeBuilder<ConsentTemplate> b)
    {
        b.Property(e => e.RiskText).HasMaxLength(ConsentTemplate.MaxTextLength);
        b.HasIndex(e => new { e.Type, e.SurgeryType }).IsUnique().HasFilter(null);
    }
}

public class ConsentFormConfiguration() : EntityConfiguration<ConsentForm>("ConsentForms")
{
    protected override void Map(EntityTypeBuilder<ConsentForm> b)
    {
        b.Property(e => e.ProcedureName).HasMaxLength(120);
        b.Property(e => e.RiskText).HasMaxLength(ConsentTemplate.MaxTextLength);
        b.Property(e => e.SignedBy).HasMaxLength(120);
    }
}

public class DischargeInstructionConfiguration() : EntityConfiguration<DischargeInstruction>("DischargeInstructions")
{
    protected override void Map(EntityTypeBuilder<DischargeInstruction> b)
    {
        b.Property(e => e.Text).HasMaxLength(-1);
        b.HasIndex(e => e.HospitalizationId).IsUnique();
    }
}

public class TestResultConfiguration() : EntityConfiguration<TestResult>("TestResults")
{
    protected override void Map(EntityTypeBuilder<TestResult> b)
    {
        b.Property(e => e.Summary).HasMaxLength(2000);
        b.Property(e => e.AttachmentPath).HasMaxLength(260);
        b.Property(e => e.Pathogen).HasMaxLength(100);
        b.Property(e => e.SampleNo).HasMaxLength(30);
        b.Property(e => e.DeviceName).HasMaxLength(100);
        b.Ignore(e => e.HasCriticalValue);
        b.HasIndex(e => new { e.Type, e.Date });
        b.HasIndex(e => new { e.AnimalId, e.Date });
        b.HasIndex(e => e.SampleNo);
        b.HasMany(e => e.Susceptibilities).WithOne(e => e.TestResult).HasForeignKey(e => e.TestResultId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Values).WithOne(e => e.TestResult).HasForeignKey(e => e.TestResultId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AntibioticSusceptibilityConfiguration() : EntityConfiguration<AntibioticSusceptibility>("AntibioticSusceptibilities")
{
    protected override void Map(EntityTypeBuilder<AntibioticSusceptibility> b)
    {
        b.Property(e => e.Antibiotic).HasMaxLength(100);
        b.HasIndex(e => new { e.TestResultId, e.Antibiotic }).IsUnique();
    }
}

public class LabValueConfiguration() : EntityConfiguration<LabValue>("LabValues")
{
    protected override void Map(EntityTypeBuilder<LabValue> b)
    {
        b.Property(e => e.Code).HasMaxLength(20);
        b.Property(e => e.ParameterName).HasMaxLength(100);
        b.Property(e => e.Unit).HasMaxLength(30);
        b.Property(e => e.Value).HasPrecision(18, 4);
        b.Property(e => e.RefLow).HasPrecision(18, 4);
        b.Property(e => e.RefHigh).HasPrecision(18, 4);
        b.Property(e => e.CriticalLow).HasPrecision(18, 4);
        b.Property(e => e.CriticalHigh).HasPrecision(18, 4);
    }
}
