namespace VotingSystem.Shared.Domain.Abstractions;

public interface IMessage;
public interface ICommandMessage: IMessage;
public interface IQueryMessage : IMessage;