namespace PetFeeder.Api.Domain;

/// <summary>Does not exist, or the user may not know that it exists. The API answers with 404.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>The user can see it but may not do this. The API answers with 403.</summary>
public class NotAllowedException(string message) : Exception(message);
