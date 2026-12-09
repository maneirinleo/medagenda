namespace MedAgenda.Domain;

/// Violação de regra de negócio (a API a converterá em HTTP 422/409).
public class DomainException(string message) : Exception(message);