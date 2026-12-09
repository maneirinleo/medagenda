namespace MedAgenda.Domain;

/// <summary>Violação de regra de negócio (HTTP 422).</summary>
public class DomainException(string message) : Exception(message);

/// <summary>Conflito com o estado atual, como horário ocupado ou e-mail repetido (HTTP 409).</summary>
public class ConflictException(string message) : DomainException(message);

/// <summary>Recurso inexistente (HTTP 404).</summary>
public class NotFoundException(string message) : DomainException(message);