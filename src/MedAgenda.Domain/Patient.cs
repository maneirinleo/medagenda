namespace MedAgenda.Domain;

public class Patient
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public DateOnly BirthDate { get; private set; }

    private Patient() { } // EF Core

    public static Patient Create(string name, string email, DateOnly birthDate, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do paciente é obrigatório.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("E-mail inválido.");
        if (birthDate > today)
            throw new DomainException("A data de nascimento não pode ser futura.");

        return new Patient
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            BirthDate = birthDate
        };
    }
}