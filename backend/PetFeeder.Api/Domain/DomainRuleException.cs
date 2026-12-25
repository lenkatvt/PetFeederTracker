namespace PetFeeder.Api.Domain;

/// <summary>A request that breaks a business rule. The API answers with 400.</summary>
public class DomainRuleException(string message) : Exception(message);
