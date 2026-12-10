namespace Quites.Application.Common.Exceptions;

/// <summary>The e-mail provider could not send the message. Trying again later may work.</summary>
public sealed class EmailDeliveryException(string message, Exception? inner = null) : Exception(message, inner);
