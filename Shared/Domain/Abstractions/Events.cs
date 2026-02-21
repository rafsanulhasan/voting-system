namespace VotingSystem.Shared.Domain.Abstractions;

public interface IEvent;
public interface IDomainEvent : IEvent;
public interface IIntegrationEvent : IEvent;
public interface INotificationEvent : IEvent;