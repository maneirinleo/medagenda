namespace MedAgenda.Domain;

public class Doctor
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Specialty { get; private set; } = string.Empty;
    public string Crm { get; private set; } = string.Empty;

    private Doctor() { } // EF Core

    public static Doctor Create(string name, string specialty, string crm)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do médico é obrigatório.");
        if (string.IsNullOrWhiteSpace(specialty))
            throw new DomainException("A especialidade é obrigatória.");
        if (string.IsNullOrWhiteSpace(crm))
            throw new DomainException("O CRM é obrigatório.");

        return new Doctor
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Specialty = specialty.Trim(),
            Crm = crm.Trim().ToUpperInvariant()
        };
    }
}